using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 流程定义的审批步骤。StepIndex 从 1 开始，按顺序执行。
    /// </summary>
    public class WorkflowStep
    {
        [Key]
        public int ID { get; set; }

        public int DefinitionID { get; set; }

        public WorkflowDefinition Definition { get; set; }

        [Display(Name = "步骤序号")]
        public int StepIndex { get; set; }

        [Display(Name = "步骤名称")]
        [StringLength(100)]
        [Required]
        public string Name { get; set; }

        [Display(Name = "审批人类型")]
        public WorkflowApproverType ApproverType { get; set; }

        /// <summary>按角色确定审批人时，角色名称列表（逗号分隔）</summary>
        [StringLength(500)]
        public string RoleNames { get; set; }

        /// <summary>指定人员时，用户标识列表（逗号分隔）</summary>
        [StringLength(500)]
        public string UserIDs { get; set; }

        /// <summary>指定人员时，用户名称快照（逗号分隔，仅用于显示）</summary>
        [StringLength(1000)]
        public string UserNames { get; set; }

        [Display(Name = "审批方式")]
        public WorkflowApproveMode ApproveMode { get; set; }

        /// <summary>是否流程的结束步骤（无条件、无审批人，到达即完成流程）</summary>
        public bool IsEndStep { get; set; }

        /// <summary>进入条件使用的参数个数：0 无条件，1 只判断参数1，2 比较参数1与参数2</summary>
        [Display(Name = "参数个数")]
        public int ParameterCount { get; set; }

        /// <summary>进入条件的比较操作符</summary>
        [Display(Name = "操作符")]
        public WorkflowConditionOperator ConditionOperator { get; set; }

        /// <summary>按部门条件（与/或/非）筛选审批人</summary>
        [Display(Name = "部门条件")]
        public WorkflowDeptConditionType DeptConditionType { get; set; }

        /// <summary>部门条件指定的部门（可空，为空时只与发起人所在部门比较）</summary>
        public int? DeptConditionDeptID { get; set; }

        [StringLength(100)]
        public string DeptConditionDeptName { get; set; }

        [Display(Name = "备注")]
        [StringLength(500)]
        public string Remark { get; set; }

        [NotMapped]
        public string ApproverTypeText
        {
            get { return WorkflowText.ApproverType(ApproverType); }
        }

        [NotMapped]
        public string ApproveModeText
        {
            get { return WorkflowText.ApproveMode(ApproveMode); }
        }

        [NotMapped]
        public string ApproverDisplay
        {
            get
            {
                if (IsEndStep)
                {
                    return "流程结束";
                }

                if (ApproverType == WorkflowApproverType.User)
                {
                    return String.IsNullOrEmpty(UserNames) ? "指定人员：" + UserIDs : "指定人员：" + UserNames;
                }

                return "角色：" + RoleNames;
            }
        }

        /// <summary>进入条件的中文描述，如「参数1 大于 3」</summary>
        [NotMapped]
        public string ConditionText
        {
            get
            {
                if (IsEndStep)
                {
                    return "无条件";
                }

                if (ParameterCount <= 0 || ConditionOperator == WorkflowConditionOperator.None)
                {
                    return "无条件";
                }

                string left = "参数1";
                string right = ParameterCount >= 2 ? "参数2" : "0";

                return String.Format("{0} {1} {2}", left, WorkflowText.ConditionOperatorSymbol(ConditionOperator), right);
            }
        }

        /// <summary>部门条件的中文描述</summary>
        [NotMapped]
        public string DeptConditionText
        {
            get
            {
                if (DeptConditionType == WorkflowDeptConditionType.None)
                {
                    return "不限制";
                }

                if (String.IsNullOrEmpty(DeptConditionDeptName))
                {
                    return String.Format("{0}：发起人所在部门", WorkflowText.DeptConditionType(DeptConditionType));
                }

                return String.Format("{0}：{1} / 发起人所在部门", WorkflowText.DeptConditionType(DeptConditionType), DeptConditionDeptName);
            }
        }
    }
}
