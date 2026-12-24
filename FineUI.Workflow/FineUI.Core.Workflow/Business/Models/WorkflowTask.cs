using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 审批任务：一个步骤到达后，为每位解析出来的审批人生成一条待办任务。
    /// </summary>
    public class WorkflowTask
    {
        [Key]
        public int ID { get; set; }

        public int InstanceID { get; set; }

        public WorkflowInstance Instance { get; set; }

        public int InstanceStepID { get; set; }

        public int StepIndex { get; set; }

        [Display(Name = "当前步骤")]
        [StringLength(100)]
        public string StepName { get; set; }

        public int ApproverID { get; set; }

        [Display(Name = "审批人")]
        [StringLength(100)]
        public string ApproverName { get; set; }

        [Display(Name = "任务状态")]
        public WorkflowTaskStatus Status { get; set; }

        [Display(Name = "审批意见")]
        [StringLength(1000)]
        public string Comment { get; set; }

        [Display(Name = "到达时间")]
        public DateTime AssignedAt { get; set; }

        public DateTime? HandledAt { get; set; }

        [NotMapped]
        public string Title
        {
            get { return Instance == null ? String.Empty : Instance.Title; }
        }

        [NotMapped]
        public string DefinitionName
        {
            get { return Instance == null ? String.Empty : Instance.DefinitionName; }
        }

        [NotMapped]
        public string CreatorName
        {
            get { return Instance == null ? String.Empty : Instance.CreatorName; }
        }

        [NotMapped]
        public string StatusText
        {
            get { return WorkflowText.TaskStatus(Status); }
        }

        [NotMapped]
        public string AssignedAtText
        {
            get { return WorkflowText.DateTimeText(AssignedAt); }
        }

        [NotMapped]
        public string HandledAtText
        {
            get { return WorkflowText.DateTimeText(HandledAt); }
        }
    }
}
