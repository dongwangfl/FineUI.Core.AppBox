using System.Threading.Tasks;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 流程事件回调。宿主项目接入业务（如审批通过后更新业务单据状态、发送通知）时，
    /// 继承 WorkflowEventListener 并替换注册即可。
    /// </summary>
    public interface IWorkflowEventListener
    {
        /// <summary>发起成功，第一步已激活</summary>
        Task OnInstanceStartedAsync(WorkflowInstance instance);

        /// <summary>某个步骤审批完成</summary>
        Task OnStepCompletedAsync(WorkflowInstance instance, WorkflowInstanceStep step);

        /// <summary>流程结束（通过 / 驳回 / 撤销）</summary>
        Task OnInstanceFinishedAsync(WorkflowInstance instance);
    }

    /// <summary>默认实现：什么都不做。</summary>
    public class WorkflowEventListener : IWorkflowEventListener
    {
        public virtual Task OnInstanceStartedAsync(WorkflowInstance instance)
        {
            return Task.CompletedTask;
        }

        public virtual Task OnStepCompletedAsync(WorkflowInstance instance, WorkflowInstanceStep step)
        {
            return Task.CompletedTask;
        }

        public virtual Task OnInstanceFinishedAsync(WorkflowInstance instance)
        {
            return Task.CompletedTask;
        }
    }
}
