using System;
using System.Collections.Generic;
using System.Linq;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 工作流库的 Code First 初始化：建库建表 + 写入示例流程定义。
    ///
    /// 模块只保存流程数据，不保存用户：审批人、角色成员、部门信息都通过宿主项目的
    /// IWorkflowUserDirectory 获取（当前接入的是 AppBox 的用户、角色与部门）。
    /// 示例流程中的角色名称取自 AppBox 的种子角色（部门管理员、系统管理员），
    /// 角色下暂时没有成员时，该步骤会被引擎自动跳过。
    /// </summary>
    public static class WorkflowDbInitializer
    {
        /// <summary>与 AppBox 种子角色对应的审批角色名称</summary>
        public const string AdministratorRoleName = "系统管理员";
        public const string DeptManagerRoleName = "部门管理员";

        public static void Initialize(WorkflowDbContext context)
        {
            context.Database.EnsureCreated();

            // 已经初始化
            if (context.Definitions.Any())
            {
                return;
            }

            DateTime now = DateTime.Now;

            context.Definitions.AddRange(GetSampleDefinitions(now));

            context.SaveChanges();
        }

        private static List<WorkflowDefinition> GetSampleDefinitions(DateTime now)
        {
            return new List<WorkflowDefinition>
            {
                new WorkflowDefinition
                {
                    Code = "leave",
                    Name = "请假申请",
                    Category = "人事",
                    Description = "部门管理员审批；请假天数大于 3 天时，再由系统管理员审批。",
                    Parameter1Name = "请假天数",
                    Parameter2Name = "3",
                    Enabled = true,
                    CreatedAt = now,
                    UpdatedAt = now,
                    Steps = new List<WorkflowStep>
                    {
                        new WorkflowStep
                        {
                            StepIndex = 1, Name = "部门管理员审批",
                            ApproverType = WorkflowApproverType.Role, RoleNames = DeptManagerRoleName,
                            ApproveMode = WorkflowApproveMode.Any,
                            ParameterCount = 0, ConditionOperator = WorkflowConditionOperator.None,
                            DeptConditionType = WorkflowDeptConditionType.None
                        },
                        new WorkflowStep
                        {
                            StepIndex = 2, Name = "系统管理员审批",
                            ApproverType = WorkflowApproverType.Role, RoleNames = AdministratorRoleName,
                            ApproveMode = WorkflowApproveMode.Any,
                            ParameterCount = 2, ConditionOperator = WorkflowConditionOperator.GreaterThan,
                            DeptConditionType = WorkflowDeptConditionType.None
                        },
                        new WorkflowStep
                        {
                            StepIndex = 3, Name = WorkflowDefinitionService.EndStepName,
                            IsEndStep = true,
                            ApproverType = WorkflowApproverType.Role, ApproveMode = WorkflowApproveMode.Any,
                            ParameterCount = 0, ConditionOperator = WorkflowConditionOperator.None,
                            DeptConditionType = WorkflowDeptConditionType.None
                        }
                    }
                },
                new WorkflowDefinition
                {
                    Code = "expense",
                    Name = "费用报销",
                    Category = "财务",
                    Description = "部门管理员审批；报销金额大于等于 5000 时，由系统管理员会签。",
                    Parameter1Name = "报销金额",
                    Parameter2Name = "5000",
                    Enabled = true,
                    CreatedAt = now,
                    UpdatedAt = now,
                    Steps = new List<WorkflowStep>
                    {
                        new WorkflowStep
                        {
                            StepIndex = 1, Name = "部门管理员审批",
                            ApproverType = WorkflowApproverType.Role, RoleNames = DeptManagerRoleName,
                            ApproveMode = WorkflowApproveMode.Any,
                            ParameterCount = 0, ConditionOperator = WorkflowConditionOperator.None,
                            DeptConditionType = WorkflowDeptConditionType.None
                        },
                        new WorkflowStep
                        {
                            StepIndex = 2, Name = "系统管理员会签",
                            ApproverType = WorkflowApproverType.Role, RoleNames = AdministratorRoleName,
                            ApproveMode = WorkflowApproveMode.All,
                            ParameterCount = 2, ConditionOperator = WorkflowConditionOperator.GreaterOrEqual,
                            DeptConditionType = WorkflowDeptConditionType.None
                        },
                        new WorkflowStep
                        {
                            StepIndex = 3, Name = WorkflowDefinitionService.EndStepName,
                            IsEndStep = true,
                            ApproverType = WorkflowApproverType.Role, ApproveMode = WorkflowApproveMode.Any,
                            ParameterCount = 0, ConditionOperator = WorkflowConditionOperator.None,
                            DeptConditionType = WorkflowDeptConditionType.None
                        }
                    }
                },
                new WorkflowDefinition
                {
                    Code = "general",
                    Name = "通用审批",
                    Category = "通用",
                    Description = "单个审批步骤，由系统管理员审批。",
                    Parameter1Name = "参数1",
                    Parameter2Name = "参数2",
                    Enabled = true,
                    CreatedAt = now,
                    UpdatedAt = now,
                    Steps = new List<WorkflowStep>
                    {
                        new WorkflowStep
                        {
                            StepIndex = 1, Name = "系统管理员审批",
                            ApproverType = WorkflowApproverType.Role, RoleNames = AdministratorRoleName,
                            ApproveMode = WorkflowApproveMode.Any,
                            ParameterCount = 0, ConditionOperator = WorkflowConditionOperator.None,
                            DeptConditionType = WorkflowDeptConditionType.None
                        },
                        new WorkflowStep
                        {
                            StepIndex = 2, Name = WorkflowDefinitionService.EndStepName,
                            IsEndStep = true,
                            ApproverType = WorkflowApproverType.Role, ApproveMode = WorkflowApproveMode.Any,
                            ParameterCount = 0, ConditionOperator = WorkflowConditionOperator.None,
                            DeptConditionType = WorkflowDeptConditionType.None
                        }
                    }
                }
            };
        }
    }
}
