using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 审批实例（一条审批任务）。发起时会把流程定义的步骤快照到实例中，
    /// 因此流程定义事后被修改也不会影响已在流转的实例。
    /// </summary>
    public class WorkflowInstance
    {
        [Key]
        public int ID { get; set; }

        public int DefinitionID { get; set; }

        [Display(Name = "流程名称")]
        [StringLength(100)]
        public string DefinitionName { get; set; }

        [Display(Name = "任务标题")]
        [StringLength(200)]
        [Required]
        public string Title { get; set; }

        [Display(Name = "任务内容")]
        [StringLength(4000)]
        public string Content { get; set; }

        /// <summary>业务类型（宿主项目对接业务单据时使用）</summary>
        [StringLength(100)]
        public string BusinessType { get; set; }

        /// <summary>业务主键（宿主项目对接业务单据时使用）</summary>
        [StringLength(100)]
        public string BusinessKey { get; set; }

        public int CreatorID { get; set; }

        [Display(Name = "发起人")]
        [StringLength(100)]
        public string CreatorName { get; set; }

        /// <summary>发起人所在部门（发起时快照，部门条件用它和审批人部门比较）</summary>
        public int? CreatorDeptID { get; set; }

        [StringLength(100)]
        public string CreatorDeptName { get; set; }

        /// <summary>流程参数1的名称快照（定义级参数，发起后不受定义修改影响）</summary>
        [StringLength(50)]
        public string Parameter1Name { get; set; }

        /// <summary>流程参数1的值（发起时填写，空表示按名称字面量比较）</summary>
        [StringLength(500)]
        public string Parameter1Value { get; set; }

        [StringLength(50)]
        public string Parameter2Name { get; set; }

        [StringLength(500)]
        public string Parameter2Value { get; set; }

        [Display(Name = "状态")]
        public WorkflowInstanceStatus Status { get; set; }

        [Display(Name = "当前步骤")]
        [StringLength(100)]
        public string CurrentStepName { get; set; }

        public int CurrentStepIndex { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? FinishedAt { get; set; }

        public List<WorkflowInstanceStep> Steps { get; set; }

        public List<WorkflowTask> Tasks { get; set; }

        public List<WorkflowHistory> Histories { get; set; }

        [NotMapped]
        public string StatusText
        {
            get { return WorkflowText.InstanceStatus(Status); }
        }

        [NotMapped]
        public string CreatedAtText
        {
            get { return WorkflowText.DateTimeText(CreatedAt); }
        }

        [NotMapped]
        public string FinishedAtText
        {
            get { return WorkflowText.DateTimeText(FinishedAt); }
        }

        /// <summary>流程参数的展示文本，如「请假天数=5；3=3」</summary>
        [NotMapped]
        public string ParameterText
        {
            get
            {
                string p1 = String.IsNullOrEmpty(Parameter1Name) ? "参数1" : Parameter1Name;
                string p2 = String.IsNullOrEmpty(Parameter2Name) ? "参数2" : Parameter2Name;

                string v1 = String.IsNullOrEmpty(Parameter1Value) ? "（未填）" : Parameter1Value;
                string v2 = String.IsNullOrEmpty(Parameter2Value) ? "（按字面量 " + p2 + " 比较）" : Parameter2Value;

                return String.Format("{0}={1}；{2}={3}", p1, v1, p2, v2);
            }
        }
    }

    /// <summary>
    /// 实例中的步骤快照：记录到达时间、审批人解析结果与完成时间，用于展示流程进度。
    /// </summary>
    public class WorkflowInstanceStep
    {
        [Key]
        public int ID { get; set; }

        public int InstanceID { get; set; }

        [Display(Name = "序号")]
        public int StepIndex { get; set; }

        [Display(Name = "步骤名称")]
        [StringLength(100)]
        public string Name { get; set; }

        public WorkflowApproverType ApproverType { get; set; }

        [StringLength(500)]
        public string RoleNames { get; set; }

        [StringLength(500)]
        public string UserIDs { get; set; }

        /// <summary>审批人解析结果快照（逗号分隔），仅用于显示</summary>
        [Display(Name = "审批人")]
        [StringLength(1000)]
        public string ApproverNames { get; set; }

        [Display(Name = "审批方式")]
        public WorkflowApproveMode ApproveMode { get; set; }

        /// <summary>是否结束步骤</summary>
        public bool IsEndStep { get; set; }

        /// <summary>进入条件参数个数（步骤快照）</summary>
        public int ParameterCount { get; set; }

        /// <summary>进入条件操作符（步骤快照）</summary>
        public WorkflowConditionOperator ConditionOperator { get; set; }

        /// <summary>部门条件类型（步骤快照）</summary>
        public WorkflowDeptConditionType DeptConditionType { get; set; }

        public int? DeptConditionDeptID { get; set; }

        [StringLength(100)]
        public string DeptConditionDeptName { get; set; }

        [Display(Name = "状态")]
        public WorkflowStepStatus Status { get; set; }

        public DateTime? ArrivedAt { get; set; }

        public DateTime? FinishedAt { get; set; }

        [NotMapped]
        public string StatusText
        {
            get { return WorkflowText.StepStatus(Status); }
        }

        [NotMapped]
        public string ApproveModeText
        {
            get { return WorkflowText.ApproveMode(ApproveMode); }
        }

        [NotMapped]
        public string ApproverTypeText
        {
            get { return WorkflowText.ApproverType(ApproverType); }
        }

        [NotMapped]
        public string ArrivedAtText
        {
            get { return WorkflowText.DateTimeText(ArrivedAt); }
        }

        [NotMapped]
        public string FinishedAtText
        {
            get { return WorkflowText.DateTimeText(FinishedAt); }
        }

        /// <summary>进入条件的中文描述（步骤快照）</summary>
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

                string right = ParameterCount >= 2 ? "参数2" : "0";
                return String.Format("参数1 {0} {1}", WorkflowText.ConditionOperatorSymbol(ConditionOperator), right);
            }
        }

        /// <summary>部门条件的中文描述（步骤快照）</summary>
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
