using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 审批历史：提交、同意、驳回、撤销、自动跳过等动作的流水记录。
    /// </summary>
    public class WorkflowHistory
    {
        [Key]
        public int ID { get; set; }

        public int InstanceID { get; set; }

        [Display(Name = "步骤序号")]
        public int StepIndex { get; set; }

        [Display(Name = "步骤名称")]
        [StringLength(100)]
        public string StepName { get; set; }

        [Display(Name = "操作")]
        [StringLength(50)]
        public string Action { get; set; }

        public int OperatorID { get; set; }

        [Display(Name = "操作人")]
        [StringLength(100)]
        public string OperatorName { get; set; }

        [Display(Name = "意见")]
        [StringLength(1000)]
        public string Comment { get; set; }

        [Display(Name = "操作时间")]
        public DateTime ActionTime { get; set; }

        [NotMapped]
        public string ActionTimeText
        {
            get { return WorkflowText.DateTimeText(ActionTime); }
        }
    }
}
