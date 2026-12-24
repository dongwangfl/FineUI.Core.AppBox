using System.Threading.Tasks;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 流程引擎：发起、同意、驳回、撤销。
    /// 页面与外部项目都通过本接口操作流程，不直接改数据库。
    /// </summary>
    public interface IWorkflowEngine
    {
        Task<WorkflowInstance> StartAsync(WorkflowStartRequest request);

        Task<WorkflowOperationResult> ApproveAsync(int taskID, int operatorID, string comment);

        Task<WorkflowOperationResult> RejectAsync(int taskID, int operatorID, string comment);

        Task<WorkflowOperationResult> CancelAsync(int instanceID, int operatorID, string comment);
    }
}
