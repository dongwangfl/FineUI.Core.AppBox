namespace FineUI.Core.Workflow
{
    /// <summary>审批实例整体状态</summary>
    public enum WorkflowInstanceStatus
    {
        /// <summary>进行中</summary>
        Running = 1,
        /// <summary>已通过</summary>
        Approved = 2,
        /// <summary>已驳回</summary>
        Rejected = 3,
        /// <summary>已撤销</summary>
        Cancelled = 4
    }

    /// <summary>实例中的单个步骤状态</summary>
    public enum WorkflowStepStatus
    {
        /// <summary>未开始</summary>
        Waiting = 0,
        /// <summary>处理中（已到达本步骤）</summary>
        Pending = 1,
        /// <summary>已完成</summary>
        Completed = 2,
        /// <summary>条件不满足，已跳过</summary>
        Skipped = 3
    }

    /// <summary>审批任务状态</summary>
    public enum WorkflowTaskStatus
    {
        /// <summary>待审批</summary>
        Pending = 1,
        /// <summary>已同意</summary>
        Approved = 2,
        /// <summary>已驳回</summary>
        Rejected = 3,
        /// <summary>已跳过（他人已处理或流程已结束）</summary>
        Skipped = 4
    }

    /// <summary>步骤审批人的确定方式</summary>
    public enum WorkflowApproverType
    {
        /// <summary>按角色自动确定（角色下的所有启用用户）</summary>
        Role = 1,
        /// <summary>指定人员</summary>
        User = 2
    }

    /// <summary>步骤的审批方式</summary>
    public enum WorkflowApproveMode
    {
        /// <summary>或签：任意一人通过即可</summary>
        Any = 1,
        /// <summary>会签：需要全部审批人通过</summary>
        All = 2
    }

    /// <summary>
    /// 步骤进入条件的比较操作符。条件形如「参数1 操作符 参数2」，
    /// 参数值在发起任务时由业务表单提供；未提供值时按参数的字面量比较。
    /// </summary>
    public enum WorkflowConditionOperator
    {
        /// <summary>无（不需要判断）</summary>
        None = 0,
        /// <summary>大于</summary>
        GreaterThan = 1,
        /// <summary>大于等于</summary>
        GreaterOrEqual = 2,
        /// <summary>等于</summary>
        Equal = 3,
        /// <summary>小于等于</summary>
        LessOrEqual = 4,
        /// <summary>小于</summary>
        LessThan = 5,
        /// <summary>不等于</summary>
        NotEqual = 6
    }

    /// <summary>
    /// 按部门条件筛选审批人：把「指定部门」与「发起人所在部门」按与/或/非组合，
    /// 过滤掉不属于该范围的审批人。例如校长角色下有多位院长时，
    /// 用「与 + 指定部门」即可只让发起人所在学院的院长审批。
    /// </summary>
    public enum WorkflowDeptConditionType
    {
        /// <summary>不限制部门</summary>
        None = 0,
        /// <summary>与：审批人部门 = 指定部门 且 = 发起人部门</summary>
        And = 1,
        /// <summary>或：审批人部门 = 指定部门 或 = 发起人部门</summary>
        Or = 2,
        /// <summary>非：审批人部门 ≠ 指定部门 且 ≠ 发起人部门</summary>
        Not = 3
    }

    /// <summary>审批动作常量（写入审批历史）</summary>
    public static class WorkflowAction
    {
        public const string Submit = "提交";
        public const string Approve = "同意";
        public const string Reject = "驳回";
        public const string Cancel = "撤销";
        public const string Skip = "自动跳过";
        public const string ConditionSkip = "条件跳过";
        public const string Finish = "流程完成";
    }
}
