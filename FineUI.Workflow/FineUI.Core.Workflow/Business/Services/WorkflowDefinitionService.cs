using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 流程定义的维护服务（流程管理页面使用）。流程与步骤都保存在数据库中，
    /// 因此配置新的审批流程不需要改代码、不需要重新发布。
    /// </summary>
    public class WorkflowDefinitionService
    {
        private readonly WorkflowDbContext _db;
        private readonly IWorkflowUserDirectory _users;

        public WorkflowDefinitionService(WorkflowDbContext db, IWorkflowUserDirectory users)
        {
            _db = db;
            _users = users;
        }

        #region 流程定义

        public async Task<List<WorkflowDefinition>> GetListAsync()
        {
            return await _db.Definitions
                .Include(d => d.Steps)
                .OrderByDescending(d => d.UpdatedAt)
                .ThenBy(d => d.ID)
                .ToListAsync();
        }

        public async Task<WorkflowDefinition> GetAsync(int definitionID)
        {
            return await _db.Definitions
                .Include(d => d.Steps)
                .FirstOrDefaultAsync(d => d.ID == definitionID);
        }

        public async Task<WorkflowDefinition> CreateAsync(string code, string name, string category, string description,
            string parameter1Name, string parameter2Name)
        {
            code = (code ?? String.Empty).Trim();
            name = (name ?? String.Empty).Trim();

            if (code.Length == 0)
            {
                throw new WorkflowException("流程编号不能为空。");
            }
            if (name.Length == 0)
            {
                throw new WorkflowException("流程名称不能为空。");
            }
            if (await _db.Definitions.AnyAsync(d => d.Code == code))
            {
                throw new WorkflowException("流程编号已存在：" + code);
            }

            DateTime now = DateTime.Now;
            WorkflowDefinition definition = new WorkflowDefinition
            {
                Code = code,
                Name = name,
                Category = (category ?? String.Empty).Trim(),
                Description = (description ?? String.Empty).Trim(),
                Parameter1Name = NormalizeParameterName(parameter1Name, "参数1"),
                Parameter2Name = NormalizeParameterName(parameter2Name, "参数2"),
                Enabled = true,
                CreatedAt = now,
                UpdatedAt = now,
                Steps = new List<WorkflowStep>()
            };

            // 每个流程都以无条件的「结束」步骤收尾，条件跳过的步骤也能看到流程正常结束
            definition.Steps.Add(new WorkflowStep
            {
                StepIndex = 1,
                Name = EndStepName,
                IsEndStep = true,
                ApproverType = WorkflowApproverType.Role,
                ApproveMode = WorkflowApproveMode.Any,
                ParameterCount = 0,
                ConditionOperator = WorkflowConditionOperator.None,
                DeptConditionType = WorkflowDeptConditionType.None
            });

            _db.Definitions.Add(definition);
            await _db.SaveChangesAsync();

            return definition;
        }

        /// <summary>结束步骤的名称（流程定义最后一步，无条件、无审批人）</summary>
        public const string EndStepName = "结束";

        public async Task UpdateAsync(int definitionID, string name, string category, string description, bool enabled,
            string parameter1Name, string parameter2Name)
        {
            WorkflowDefinition definition = await _db.Definitions.FirstOrDefaultAsync(d => d.ID == definitionID);
            if (definition == null)
            {
                throw new WorkflowException("流程不存在。");
            }

            name = (name ?? String.Empty).Trim();
            if (name.Length == 0)
            {
                throw new WorkflowException("流程名称不能为空。");
            }

            definition.Name = name;
            definition.Category = (category ?? String.Empty).Trim();
            definition.Description = (description ?? String.Empty).Trim();
            definition.Enabled = enabled;
            definition.Parameter1Name = NormalizeParameterName(parameter1Name, "参数1");
            definition.Parameter2Name = NormalizeParameterName(parameter2Name, "参数2");
            definition.UpdatedAt = DateTime.Now;

            await _db.SaveChangesAsync();
        }

        private static string NormalizeParameterName(string value, string defaultValue)
        {
            string name = (value ?? String.Empty).Trim();
            return name.Length == 0 ? defaultValue : name;
        }

        public async Task DeleteAsync(int definitionID)
        {
            WorkflowDefinition definition = await _db.Definitions
                .Include(d => d.Steps)
                .FirstOrDefaultAsync(d => d.ID == definitionID);
            if (definition == null)
            {
                throw new WorkflowException("流程不存在。");
            }

            bool hasRunning = await _db.Instances
                .AnyAsync(i => i.DefinitionID == definitionID && i.Status == WorkflowInstanceStatus.Running);
            if (hasRunning)
            {
                throw new WorkflowException("该流程还有进行中的审批任务，不能删除。");
            }

            _db.Definitions.Remove(definition);
            await _db.SaveChangesAsync();
        }

        #endregion

        #region 流程步骤

        /// <summary>
        /// 新增或修改步骤。stepID 为 0 时表示新增（插入到「结束」步骤之前）。
        /// parameterCount / conditionOperator 是进入条件，deptCondition* 是按部门筛选审批人的条件。
        /// </summary>
        public async Task SaveStepAsync(int definitionID, int stepID, string name, WorkflowApproverType approverType,
            string[] roleNames, string[] userIDs, WorkflowApproveMode approveMode, string remark,
            int parameterCount, WorkflowConditionOperator conditionOperator,
            WorkflowDeptConditionType deptConditionType, int? deptConditionDeptID, string deptConditionDeptName)
        {
            WorkflowDefinition definition = await _db.Definitions
                .Include(d => d.Steps)
                .FirstOrDefaultAsync(d => d.ID == definitionID);
            if (definition == null)
            {
                throw new WorkflowException("流程不存在。");
            }

            name = (name ?? String.Empty).Trim();
            if (name.Length == 0)
            {
                throw new WorkflowException("步骤名称不能为空。");
            }

            if (parameterCount < 0 || parameterCount > 2)
            {
                throw new WorkflowException("进入条件最多使用 2 个参数。");
            }
            if (parameterCount > 0 && conditionOperator == WorkflowConditionOperator.None)
            {
                throw new WorkflowException("使用流程参数时，请选择比较操作符。");
            }
            if (parameterCount == 0)
            {
                conditionOperator = WorkflowConditionOperator.None;
            }

            string roleText = String.Empty;
            string userIDText = String.Empty;
            string userNameText = String.Empty;

            if (approverType == WorkflowApproverType.Role)
            {
                string[] roles = (roleNames ?? new string[0])
                    .Where(r => !String.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .Distinct()
                    .ToArray();
                if (roles.Length == 0)
                {
                    throw new WorkflowException("按角色审批时，请至少选择一个审批角色。");
                }

                IReadOnlyList<WorkflowRoleInfo> allRoles = await _users.GetRolesAsync();
                string[] unknown = roles.Where(r => allRoles.All(x => x.Name != r)).ToArray();
                if (unknown.Length > 0)
                {
                    throw new WorkflowException("角色不存在：" + String.Join("、", unknown));
                }

                roleText = String.Join(",", roles);
            }
            else
            {
                List<int> ids = (userIDs ?? new string[0])
                    .Where(v => !String.IsNullOrWhiteSpace(v))
                    .Select(v =>
                    {
                        int id;
                        return int.TryParse(v, out id) ? id : 0;
                    })
                    .Where(id => id > 0)
                    .Distinct()
                    .ToList();
                if (ids.Count == 0)
                {
                    throw new WorkflowException("指定人员审批时，请至少选择一个审批人员。");
                }

                IReadOnlyList<WorkflowUserInfo> users = await _users.GetUsersByIdsAsync(ids);
                if (users.Count != ids.Count)
                {
                    throw new WorkflowException("指定的审批人员不存在。");
                }

                userIDText = String.Join(",", ids);
                userNameText = String.Join("、", users
                    .Select(u => String.IsNullOrEmpty(u.DisplayName) ? u.Name : u.DisplayName)
                    .ToArray());
            }

            WorkflowStep step;
            if (stepID > 0)
            {
                step = definition.Steps.FirstOrDefault(s => s.ID == stepID);
                if (step == null)
                {
                    throw new WorkflowException("步骤不存在。");
                }
                if (step.IsEndStep)
                {
                    throw new WorkflowException("结束步骤不允许修改。");
                }
            }
            else
            {
                // 新增步骤插到「结束」步骤之前
                EnsureEndStep(definition);

                WorkflowStep endStep = definition.Steps.FirstOrDefault(s => s.IsEndStep);
                int nextIndex = endStep.StepIndex;
                endStep.StepIndex = nextIndex + 1;

                step = new WorkflowStep { DefinitionID = definition.ID, StepIndex = nextIndex };
                definition.Steps.Add(step);
            }

            step.Name = name;
            step.ApproverType = approverType;
            step.RoleNames = roleText;
            step.UserIDs = userIDText;
            step.UserNames = userNameText;
            step.ApproveMode = approveMode;
            step.Remark = (remark ?? String.Empty).Trim();
            step.ParameterCount = parameterCount;
            step.ConditionOperator = conditionOperator;
            step.DeptConditionType = deptConditionType;
            step.DeptConditionDeptID = deptConditionType == WorkflowDeptConditionType.None ? null : deptConditionDeptID;
            step.DeptConditionDeptName = deptConditionType == WorkflowDeptConditionType.None ? String.Empty : (deptConditionDeptName ?? String.Empty).Trim();

            definition.UpdatedAt = DateTime.Now;

            await _db.SaveChangesAsync();
        }

        /// <summary>确保流程定义有且仅有一个「结束」步骤，并排在最后</summary>
        private void EnsureEndStep(WorkflowDefinition definition)
        {
            if (definition.Steps == null)
            {
                definition.Steps = new List<WorkflowStep>();
            }

            WorkflowStep endStep = definition.Steps.FirstOrDefault(s => s.IsEndStep);
            if (endStep == null)
            {
                int nextIndex = definition.Steps.Count == 0 ? 1 : definition.Steps.Max(s => s.StepIndex) + 1;
                definition.Steps.Add(new WorkflowStep
                {
                    DefinitionID = definition.ID,
                    StepIndex = nextIndex,
                    Name = EndStepName,
                    IsEndStep = true,
                    ApproverType = WorkflowApproverType.Role,
                    ApproveMode = WorkflowApproveMode.Any
                });
                return;
            }

            int maxIndex = definition.Steps.Where(s => !s.IsEndStep).Select(s => s.StepIndex).DefaultIfEmpty(0).Max();
            if (endStep.StepIndex <= maxIndex)
            {
                endStep.StepIndex = maxIndex + 1;
            }
        }

        public async Task DeleteStepAsync(int stepID)
        {
            WorkflowStep step = await _db.Steps.FirstOrDefaultAsync(s => s.ID == stepID);
            if (step == null)
            {
                throw new WorkflowException("步骤不存在。");
            }
            if (step.IsEndStep)
            {
                throw new WorkflowException("结束步骤不允许删除。");
            }

            int definitionID = step.DefinitionID;
            _db.Steps.Remove(step);
            await _db.SaveChangesAsync();

            await RenumberAsync(definitionID);
        }

        /// <summary>上移/下移步骤（与相邻步骤交换顺序，结束步骤固定在最后）</summary>
        public async Task MoveStepAsync(int stepID, bool moveUp)
        {
            WorkflowStep step = await _db.Steps.FirstOrDefaultAsync(s => s.ID == stepID);
            if (step == null)
            {
                throw new WorkflowException("步骤不存在。");
            }
            if (step.IsEndStep)
            {
                throw new WorkflowException("结束步骤不允许移动。");
            }

            List<WorkflowStep> steps = await _db.Steps
                .Where(s => s.DefinitionID == step.DefinitionID)
                .OrderBy(s => s.StepIndex)
                .ToListAsync();

            int index = steps.FindIndex(s => s.ID == stepID);
            int target = moveUp ? index - 1 : index + 1;
            if (index < 0 || target < 0 || target >= steps.Count)
            {
                return;
            }
            if (steps[target].IsEndStep)
            {
                return;
            }

            int temp = steps[index].StepIndex;
            steps[index].StepIndex = steps[target].StepIndex;
            steps[target].StepIndex = temp;

            await _db.SaveChangesAsync();
        }

        private async Task RenumberAsync(int definitionID)
        {
            List<WorkflowStep> steps = await _db.Steps
                .Where(s => s.DefinitionID == definitionID)
                .OrderBy(s => s.IsEndStep)
                .ThenBy(s => s.StepIndex)
                .ToListAsync();

            for (int i = 0; i < steps.Count; i++)
            {
                steps[i].StepIndex = i + 1;
            }

            WorkflowDefinition definition = await _db.Definitions.FirstOrDefaultAsync(d => d.ID == definitionID);
            if (definition != null)
            {
                definition.UpdatedAt = DateTime.Now;
            }

            await _db.SaveChangesAsync();
        }

        #endregion
    }
}
