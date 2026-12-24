using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 流程引擎实现：所有流程流转逻辑集中在这里，流程的差异通过数据库中的流程定义表达，
    /// 因此新增审批流程不需要修改代码。
    ///
    /// 流转规则：
    /// - 步骤可配置「进入条件」（0/1/2 个流程参数 + 比较操作符），条件不满足的步骤自动跳过；
    /// - 步骤可配置「按部门条件」（与/或/非 + 指定部门），按部门筛选解析出来的审批人；
    /// - 流程定义最后一步是「结束」步骤，步骤全部走完（含条件跳过）后到达结束步骤，实例标记为已完成。
    /// </summary>
    public class WorkflowEngine : IWorkflowEngine
    {
        private readonly WorkflowDbContext _db;
        private readonly IWorkflowApproverResolver _resolver;
        private readonly IWorkflowUserDirectory _users;
        private readonly IWorkflowEventListener _listener;

        public WorkflowEngine(WorkflowDbContext db, IWorkflowApproverResolver resolver, IWorkflowUserDirectory users, IWorkflowEventListener listener)
        {
            _db = db;
            _resolver = resolver;
            _users = users;
            _listener = listener;
        }

        #region 发起

        public async Task<WorkflowInstance> StartAsync(WorkflowStartRequest request)
        {
            if (request == null)
            {
                throw new WorkflowException("请求参数不能为空。");
            }

            WorkflowDefinition definition = await _db.Definitions
                .Include(d => d.Steps)
                .FirstOrDefaultAsync(d => d.ID == request.DefinitionID);

            if (definition == null)
            {
                throw new WorkflowException("流程不存在。");
            }
            if (!definition.Enabled)
            {
                throw new WorkflowException("流程已停用，不能发起。");
            }
            if (definition.Steps == null || definition.Steps.Count == 0)
            {
                throw new WorkflowException("该流程还没有配置审批步骤。");
            }
            if (String.IsNullOrWhiteSpace(request.Title))
            {
                throw new WorkflowException("任务标题不能为空。");
            }

            WorkflowUserInfo creator = await _users.FindUserAsync(request.CreatorID);
            if (creator == null)
            {
                throw new WorkflowException("发起人不存在。");
            }

            DateTime now = DateTime.Now;

            WorkflowInstance instance = new WorkflowInstance
            {
                DefinitionID = definition.ID,
                DefinitionName = definition.Name,
                Title = request.Title.Trim(),
                Content = request.Content ?? String.Empty,
                BusinessType = request.BusinessType ?? String.Empty,
                BusinessKey = request.BusinessKey ?? String.Empty,
                CreatorID = creator.ID,
                CreatorName = DisplayName(creator),
                CreatorDeptID = creator.DeptID,
                CreatorDeptName = creator.DeptName,
                Parameter1Name = definition.Parameter1Name ?? String.Empty,
                Parameter1Value = request.Parameter1 ?? String.Empty,
                Parameter2Name = definition.Parameter2Name ?? String.Empty,
                Parameter2Value = request.Parameter2 ?? String.Empty,
                Status = WorkflowInstanceStatus.Running,
                CurrentStepIndex = 0,
                CurrentStepName = String.Empty,
                CreatedAt = now,
                Steps = new List<WorkflowInstanceStep>(),
                Tasks = new List<WorkflowTask>(),
                Histories = new List<WorkflowHistory>()
            };

            // 步骤快照：流程定义以后被修改，不影响已经在流转的实例
            foreach (WorkflowStep definitionStep in definition.Steps.OrderBy(s => s.StepIndex))
            {
                instance.Steps.Add(new WorkflowInstanceStep
                {
                    StepIndex = definitionStep.StepIndex,
                    Name = definitionStep.Name,
                    ApproverType = definitionStep.ApproverType,
                    RoleNames = definitionStep.RoleNames ?? String.Empty,
                    UserIDs = definitionStep.UserIDs ?? String.Empty,
                    ApproverNames = definitionStep.UserNames ?? String.Empty,
                    ApproveMode = definitionStep.ApproveMode,
                    IsEndStep = definitionStep.IsEndStep,
                    ParameterCount = definitionStep.ParameterCount,
                    ConditionOperator = definitionStep.ConditionOperator,
                    DeptConditionType = definitionStep.DeptConditionType,
                    DeptConditionDeptID = definitionStep.DeptConditionDeptID,
                    DeptConditionDeptName = definitionStep.DeptConditionDeptName,
                    Status = WorkflowStepStatus.Waiting
                });
            }

            instance.Histories.Add(new WorkflowHistory
            {
                StepIndex = 0,
                StepName = String.Empty,
                Action = WorkflowAction.Submit,
                OperatorID = creator.ID,
                OperatorName = instance.CreatorName,
                Comment = String.Empty,
                ActionTime = now
            });

            _db.Instances.Add(instance);
            await _db.SaveChangesAsync();

            // 从第一步开始流转（不满足条件的步骤自动跳过，直至需要审批或到达结束步骤）
            await AdvanceAsync(instance, instance.Steps.OrderBy(s => s.StepIndex).First());
            await _db.SaveChangesAsync();

            await _listener.OnInstanceStartedAsync(instance);

            return instance;
        }

        #endregion

        #region 步骤流转

        /// <summary>
        /// 从给定步骤开始流转：遇到结束步骤则完成流程；进入条件不满足或没有可用审批人则跳过，继续下一步；
        /// 否则激活该步骤并为审批人生成待办任务。
        /// </summary>
        private async Task AdvanceAsync(WorkflowInstance instance, WorkflowInstanceStep step)
        {
            DateTime now = DateTime.Now;

            while (step != null)
            {
                // 结束步骤：无条件到达，流程完成
                if (step.IsEndStep)
                {
                    step.Status = WorkflowStepStatus.Completed;
                    step.ArrivedAt = step.ArrivedAt ?? now;
                    step.FinishedAt = now;

                    instance.Status = WorkflowInstanceStatus.Approved;
                    instance.FinishedAt = now;
                    instance.CurrentStepIndex = step.StepIndex;
                    instance.CurrentStepName = step.Name;

                    _db.Histories.Add(new WorkflowHistory
                    {
                        InstanceID = instance.ID,
                        StepIndex = step.StepIndex,
                        StepName = step.Name,
                        Action = WorkflowAction.Finish,
                        OperatorID = 0,
                        OperatorName = "系统",
                        Comment = "流程已完成。",
                        ActionTime = now
                    });

                    return;
                }

                // 进入条件不满足：跳过本步骤
                if (!IsConditionMatched(instance, step))
                {
                    step.Status = WorkflowStepStatus.Skipped;
                    step.ArrivedAt = step.ArrivedAt ?? now;
                    step.FinishedAt = now;

                    _db.Histories.Add(new WorkflowHistory
                    {
                        InstanceID = instance.ID,
                        StepIndex = step.StepIndex,
                        StepName = step.Name,
                        Action = WorkflowAction.ConditionSkip,
                        OperatorID = 0,
                        OperatorName = "系统",
                        Comment = String.Format("进入条件不满足（{0}），跳过本步骤。", step.ConditionText),
                        ActionTime = now
                    });

                    step = GetNextStep(instance, step);
                    continue;
                }

                // 审批人解析 + 按部门条件筛选
                IReadOnlyList<WorkflowUserInfo> approvers = await _resolver.ResolveAsync(step.ApproverType, step.RoleNames, step.UserIDs);
                approvers = WorkflowCondition.FilterApprovers(step.DeptConditionType, step.DeptConditionDeptID, approvers, instance.CreatorDeptID);

                if (approvers.Count == 0)
                {
                    step.Status = WorkflowStepStatus.Skipped;
                    step.ArrivedAt = step.ArrivedAt ?? now;
                    step.FinishedAt = now;

                    string comment = step.DeptConditionType == WorkflowDeptConditionType.None
                        ? "未找到符合条件的审批人，自动跳过本步骤。"
                        : "没有满足部门条件的审批人，自动跳过本步骤。";

                    _db.Histories.Add(new WorkflowHistory
                    {
                        InstanceID = instance.ID,
                        StepIndex = step.StepIndex,
                        StepName = step.Name,
                        Action = WorkflowAction.Skip,
                        OperatorID = 0,
                        OperatorName = "系统",
                        Comment = comment,
                        ActionTime = now
                    });

                    step = GetNextStep(instance, step);
                    continue;
                }

                step.Status = WorkflowStepStatus.Pending;
                step.ArrivedAt = now;
                step.ApproverNames = String.Join("、", approvers.Select(DisplayName).ToArray());

                instance.CurrentStepIndex = step.StepIndex;
                instance.CurrentStepName = step.Name;

                foreach (WorkflowUserInfo approver in approvers)
                {
                    _db.Tasks.Add(new WorkflowTask
                    {
                        InstanceID = instance.ID,
                        InstanceStepID = step.ID,
                        StepIndex = step.StepIndex,
                        StepName = step.Name,
                        ApproverID = approver.ID,
                        ApproverName = DisplayName(approver),
                        Status = WorkflowTaskStatus.Pending,
                        Comment = String.Empty,
                        AssignedAt = now
                    });
                }

                return;
            }

            // 没有结束步骤的旧流程：所有步骤走完即完成
            instance.Status = WorkflowInstanceStatus.Approved;
            instance.FinishedAt = now;
            instance.CurrentStepName = String.Empty;
        }

        private static WorkflowInstanceStep GetNextStep(WorkflowInstance instance, WorkflowInstanceStep current)
        {
            return instance.Steps
                .Where(s => s.StepIndex > current.StepIndex)
                .OrderBy(s => s.StepIndex)
                .FirstOrDefault();
        }

        /// <summary>
        /// 判断步骤的进入条件是否满足。条件中的参数值来自实例快照：
        /// 发起时填了值就用填入的值，没填则用参数名称本身（可以写常量，如「3」）。
        /// </summary>
        private static bool IsConditionMatched(WorkflowInstance instance, WorkflowInstanceStep step)
        {
            string parameter1 = ParameterValue(instance.Parameter1Name, instance.Parameter1Value);
            string parameter2 = ParameterValue(instance.Parameter2Name, instance.Parameter2Value);

            return WorkflowCondition.IsStepApplicable(step.ParameterCount, step.ConditionOperator, parameter1, parameter2);
        }

        private static string ParameterValue(string name, string value)
        {
            return String.IsNullOrEmpty(value) ? (name ?? String.Empty) : value;
        }

        #endregion

        #region 同意

        public async Task<WorkflowOperationResult> ApproveAsync(int taskID, int operatorID, string comment)
        {
            WorkflowTask task = await _db.Tasks.FirstOrDefaultAsync(t => t.ID == taskID);
            if (task == null)
            {
                return WorkflowOperationResult.Fail("审批任务不存在。");
            }
            if (task.Status != WorkflowTaskStatus.Pending)
            {
                return WorkflowOperationResult.Fail("该审批任务已处理。");
            }
            if (task.ApproverID != operatorID)
            {
                return WorkflowOperationResult.Fail("您不是该任务的审批人。");
            }

            WorkflowInstance instance = await _db.Instances.Include(i => i.Steps)
                .FirstOrDefaultAsync(i => i.ID == task.InstanceID);
            if (instance == null)
            {
                return WorkflowOperationResult.Fail("审批实例不存在。");
            }
            if (instance.Status != WorkflowInstanceStatus.Running)
            {
                return WorkflowOperationResult.Fail("该流程已经结束。");
            }

            WorkflowInstanceStep step = instance.Steps.FirstOrDefault(s => s.ID == task.InstanceStepID);
            if (step == null)
            {
                return WorkflowOperationResult.Fail("流程步骤数据缺失。");
            }

            DateTime now = DateTime.Now;
            string operatorName = await GetOperatorNameAsync(operatorID);

            task.Status = WorkflowTaskStatus.Approved;
            task.Comment = comment ?? String.Empty;
            task.HandledAt = now;

            _db.Histories.Add(new WorkflowHistory
            {
                InstanceID = instance.ID,
                StepIndex = step.StepIndex,
                StepName = step.Name,
                Action = WorkflowAction.Approve,
                OperatorID = operatorID,
                OperatorName = operatorName,
                Comment = comment ?? String.Empty,
                ActionTime = now
            });

            await _db.SaveChangesAsync();

            bool stepCompleted;
            if (step.ApproveMode == WorkflowApproveMode.Any)
            {
                stepCompleted = true;

                // 或签：同步骤其他人的待办直接跳过
                List<WorkflowTask> others = await _db.Tasks
                    .Where(t => t.InstanceStepID == step.ID && t.Status == WorkflowTaskStatus.Pending)
                    .ToListAsync();
                foreach (WorkflowTask other in others)
                {
                    other.Status = WorkflowTaskStatus.Skipped;
                    other.Comment = "本步骤已由他人处理。";
                    other.HandledAt = now;
                }
            }
            else
            {
                // 会签：必须全部通过
                stepCompleted = !await _db.Tasks
                    .AnyAsync(t => t.InstanceStepID == step.ID && t.Status == WorkflowTaskStatus.Pending);
            }

            if (stepCompleted)
            {
                step.Status = WorkflowStepStatus.Completed;
                step.FinishedAt = now;

                await _db.SaveChangesAsync();
                await _listener.OnStepCompletedAsync(instance, step);

                await AdvanceAsync(instance, GetNextStep(instance, step));
            }

            await _db.SaveChangesAsync();

            if (instance.Status != WorkflowInstanceStatus.Running)
            {
                await _listener.OnInstanceFinishedAsync(instance);
            }

            return WorkflowOperationResult.Ok("审批已提交。");
        }

        #endregion

        #region 驳回

        public async Task<WorkflowOperationResult> RejectAsync(int taskID, int operatorID, string comment)
        {
            WorkflowTask task = await _db.Tasks.FirstOrDefaultAsync(t => t.ID == taskID);
            if (task == null)
            {
                return WorkflowOperationResult.Fail("审批任务不存在。");
            }
            if (task.Status != WorkflowTaskStatus.Pending)
            {
                return WorkflowOperationResult.Fail("该审批任务已处理。");
            }
            if (task.ApproverID != operatorID)
            {
                return WorkflowOperationResult.Fail("您不是该任务的审批人。");
            }

            WorkflowInstance instance = await _db.Instances.Include(i => i.Steps)
                .FirstOrDefaultAsync(i => i.ID == task.InstanceID);
            if (instance == null)
            {
                return WorkflowOperationResult.Fail("审批实例不存在。");
            }
            if (instance.Status != WorkflowInstanceStatus.Running)
            {
                return WorkflowOperationResult.Fail("该流程已经结束。");
            }

            WorkflowInstanceStep step = instance.Steps.FirstOrDefault(s => s.ID == task.InstanceStepID);
            if (step == null)
            {
                return WorkflowOperationResult.Fail("流程步骤数据缺失。");
            }

            DateTime now = DateTime.Now;
            string operatorName = await GetOperatorNameAsync(operatorID);

            task.Status = WorkflowTaskStatus.Rejected;
            task.Comment = comment ?? String.Empty;
            task.HandledAt = now;

            step.Status = WorkflowStepStatus.Completed;
            step.FinishedAt = now;

            instance.Status = WorkflowInstanceStatus.Rejected;
            instance.FinishedAt = now;

            _db.Histories.Add(new WorkflowHistory
            {
                InstanceID = instance.ID,
                StepIndex = step.StepIndex,
                StepName = step.Name,
                Action = WorkflowAction.Reject,
                OperatorID = operatorID,
                OperatorName = operatorName,
                Comment = comment ?? String.Empty,
                ActionTime = now
            });

            await _db.SaveChangesAsync();

            // 流程结束，其余待办全部作废
            List<WorkflowTask> pendings = await _db.Tasks
                .Where(t => t.InstanceID == instance.ID && t.Status == WorkflowTaskStatus.Pending)
                .ToListAsync();
            foreach (WorkflowTask pending in pendings)
            {
                pending.Status = WorkflowTaskStatus.Skipped;
                pending.Comment = "流程已被驳回。";
                pending.HandledAt = now;
            }

            await _db.SaveChangesAsync();

            await _listener.OnInstanceFinishedAsync(instance);

            return WorkflowOperationResult.Ok("已驳回该流程。");
        }

        #endregion

        #region 撤销

        public async Task<WorkflowOperationResult> CancelAsync(int instanceID, int operatorID, string comment)
        {
            WorkflowInstance instance = await _db.Instances.Include(i => i.Steps)
                .FirstOrDefaultAsync(i => i.ID == instanceID);
            if (instance == null)
            {
                return WorkflowOperationResult.Fail("审批实例不存在。");
            }
            if (instance.Status != WorkflowInstanceStatus.Running)
            {
                return WorkflowOperationResult.Fail("该流程已经结束。");
            }
            if (instance.CreatorID != operatorID)
            {
                return WorkflowOperationResult.Fail("只有发起人可以撤销该流程。");
            }

            DateTime now = DateTime.Now;
            string operatorName = await GetOperatorNameAsync(operatorID);

            instance.Status = WorkflowInstanceStatus.Cancelled;
            instance.FinishedAt = now;

            _db.Histories.Add(new WorkflowHistory
            {
                InstanceID = instance.ID,
                StepIndex = instance.CurrentStepIndex,
                StepName = instance.CurrentStepName,
                Action = WorkflowAction.Cancel,
                OperatorID = operatorID,
                OperatorName = operatorName,
                Comment = comment ?? String.Empty,
                ActionTime = now
            });

            await _db.SaveChangesAsync();

            List<WorkflowTask> pendings = await _db.Tasks
                .Where(t => t.InstanceID == instance.ID && t.Status == WorkflowTaskStatus.Pending)
                .ToListAsync();
            foreach (WorkflowTask pending in pendings)
            {
                pending.Status = WorkflowTaskStatus.Skipped;
                pending.Comment = "发起人已撤销该流程。";
                pending.HandledAt = now;
            }

            await _db.SaveChangesAsync();

            await _listener.OnInstanceFinishedAsync(instance);

            return WorkflowOperationResult.Ok("已撤销该流程。");
        }

        #endregion

        #region 工具方法

        private async Task<string> GetOperatorNameAsync(int operatorID)
        {
            WorkflowUserInfo user = await _users.FindUserAsync(operatorID);
            if (user == null)
            {
                return operatorID.ToString();
            }

            return DisplayName(user);
        }

        private static string DisplayName(WorkflowUserInfo user)
        {
            return String.IsNullOrEmpty(user.DisplayName) ? user.Name : user.DisplayName;
        }

        #endregion
    }
}
