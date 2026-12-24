using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 流程定义：可在此处（或流程管理页面）配置步骤，不需要修改代码。
    /// </summary>
    public class WorkflowDefinition
    {
        [Key]
        public int ID { get; set; }

        [Display(Name = "流程编号")]
        [StringLength(50)]
        [Required]
        public string Code { get; set; }

        [Display(Name = "流程名称")]
        [StringLength(100)]
        [Required]
        public string Name { get; set; }

        [Display(Name = "分类")]
        [StringLength(50)]
        public string Category { get; set; }

        [Display(Name = "说明")]
        [StringLength(500)]
        public string Description { get; set; }

        [Display(Name = "启用")]
        public bool Enabled { get; set; }

        /// <summary>通用参数1的名称（如「请假天数」），发起任务时由业务表单/发起人填值</summary>
        [Display(Name = "参数1")]
        [StringLength(50)]
        public string Parameter1Name { get; set; }

        /// <summary>通用参数2的名称（可写常量，如「3」），发起任务时未填值时按字面量比较</summary>
        [Display(Name = "参数2")]
        [StringLength(50)]
        public string Parameter2Name { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public List<WorkflowStep> Steps { get; set; }

        [NotMapped]
        public string EnabledText
        {
            get { return Enabled ? "启用" : "停用"; }
        }

        [NotMapped]
        public int StepCount
        {
            get { return Steps == null ? 0 : Steps.Count; }
        }

        [NotMapped]
        public string UpdatedAtText
        {
            get { return WorkflowText.DateTimeText(UpdatedAt); }
        }
    }
}
