using System;

namespace FineUI.Core.Workflow
{
    /// <summary>流程业务异常（提示给用户的消息）</summary>
    public class WorkflowException : Exception
    {
        public WorkflowException(string message) : base(message)
        {
        }
    }

    /// <summary>发起审批的请求参数</summary>
    public class WorkflowStartRequest
    {
        public int DefinitionID { get; set; }

        public string Title { get; set; }

        public string Content { get; set; }

        public int CreatorID { get; set; }

        /// <summary>流程参数1的值（可选，绑定业务表单字段，如「请假天数」）</summary>
        public string Parameter1 { get; set; }

        /// <summary>流程参数2的值（可选，未填时按定义中的参数2名称字面量比较，如「3」）</summary>
        public string Parameter2 { get; set; }

        /// <summary>业务类型（可选，供宿主项目对接业务单据）</summary>
        public string BusinessType { get; set; }

        /// <summary>业务主键（可选，供宿主项目对接业务单据）</summary>
        public string BusinessKey { get; set; }
    }

    /// <summary>流程操作结果</summary>
    public class WorkflowOperationResult
    {
        public bool Success { get; private set; }

        public string Message { get; private set; }

        public static WorkflowOperationResult Ok(string message)
        {
            return new WorkflowOperationResult { Success = true, Message = message };
        }

        public static WorkflowOperationResult Fail(string message)
        {
            return new WorkflowOperationResult { Success = false, Message = message };
        }
    }
}
