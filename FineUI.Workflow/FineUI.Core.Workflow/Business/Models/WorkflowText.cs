using System;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 枚举的中文显示文本，供页面绑定使用。
    /// </summary>
    public static class WorkflowText
    {
        public static string InstanceStatus(WorkflowInstanceStatus status)
        {
            switch (status)
            {
                case WorkflowInstanceStatus.Approved: return "已完成";
                case WorkflowInstanceStatus.Rejected: return "已驳回";
                case WorkflowInstanceStatus.Cancelled: return "已撤销";
                default: return "进行中";
            }
        }

        public static string StepStatus(WorkflowStepStatus status)
        {
            switch (status)
            {
                case WorkflowStepStatus.Pending: return "处理中";
                case WorkflowStepStatus.Completed: return "已完成";
                case WorkflowStepStatus.Skipped: return "条件跳过";
                default: return "未开始";
            }
        }

        public static string TaskStatus(WorkflowTaskStatus status)
        {
            switch (status)
            {
                case WorkflowTaskStatus.Approved: return "已同意";
                case WorkflowTaskStatus.Rejected: return "已驳回";
                case WorkflowTaskStatus.Skipped: return "已跳过";
                default: return "待审批";
            }
        }

        public static string ApproverType(WorkflowApproverType type)
        {
            return type == WorkflowApproverType.User ? "指定人员" : "按角色";
        }

        public static string ApproveMode(WorkflowApproveMode mode)
        {
            return mode == WorkflowApproveMode.All ? "会签" : "或签";
        }

        public static string ConditionOperator(WorkflowConditionOperator value)
        {
            switch (value)
            {
                case WorkflowConditionOperator.GreaterThan: return "大于";
                case WorkflowConditionOperator.GreaterOrEqual: return "大于等于";
                case WorkflowConditionOperator.Equal: return "等于";
                case WorkflowConditionOperator.LessOrEqual: return "小于等于";
                case WorkflowConditionOperator.LessThan: return "小于";
                case WorkflowConditionOperator.NotEqual: return "不等于";
                default: return "无";
            }
        }

        /// <summary>操作符的符号形式，便于页面拼接条件表达式</summary>
        public static string ConditionOperatorSymbol(WorkflowConditionOperator value)
        {
            switch (value)
            {
                case WorkflowConditionOperator.GreaterThan: return ">";
                case WorkflowConditionOperator.GreaterOrEqual: return ">=";
                case WorkflowConditionOperator.Equal: return "=";
                case WorkflowConditionOperator.LessOrEqual: return "<=";
                case WorkflowConditionOperator.LessThan: return "<";
                case WorkflowConditionOperator.NotEqual: return "≠";
                default: return String.Empty;
            }
        }

        public static string DeptConditionType(WorkflowDeptConditionType value)
        {
            switch (value)
            {
                case WorkflowDeptConditionType.And: return "与";
                case WorkflowDeptConditionType.Or: return "或";
                case WorkflowDeptConditionType.Not: return "非";
                default: return "无";
            }
        }

        public static string DateTimeText(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("yyyy-MM-dd HH:mm") : String.Empty;
        }
    }
}
