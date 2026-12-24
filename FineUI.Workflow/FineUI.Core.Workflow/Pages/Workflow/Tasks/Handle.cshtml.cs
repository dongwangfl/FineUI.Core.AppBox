using System;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages.Tasks
{
    public partial class HandleModel : WfAuthorizedPageBase
    {
        private WorkflowTask _task;
        private WorkflowInstanceStep _instanceStep;

        public WorkflowInstance Instance { get; private set; }

        #region Page_Init

        public async Task Page_InitAsync(object sender, EventArgs e)
        {
            int taskID = GetQueryInt("id");

            _task = await DB.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.ID == taskID);
            if (_task == null)
            {
                FineUI.Core.PageContext.AbortPage("审批任务不存在！", ActiveWindow.HideCommand());
                return;
            }

            int? identityID = CurrentUserID;
            if (identityID == null || _task.ApproverID != identityID.Value)
            {
                FineUI.Core.PageContext.AbortPage("您不是该任务的审批人！", MessageBoxKind.Error, ActiveWindow.HideCommand());
                return;
            }

            if (_task.Status != WorkflowTaskStatus.Pending)
            {
                FineUI.Core.PageContext.AbortPage("该审批任务已处理！", MessageBoxKind.Error, ActiveWindow.HideCommand());
                return;
            }

            Instance = await DB.Instances.AsNoTracking().FirstOrDefaultAsync(i => i.ID == _task.InstanceID);
            if (Instance == null)
            {
                FineUI.Core.PageContext.AbortPage("审批实例不存在！", MessageBoxKind.Error, ActiveWindow.HideCommand());
                return;
            }

            if (Instance.Status != WorkflowInstanceStatus.Running)
            {
                FineUI.Core.PageContext.AbortPage("该流程已经结束！", MessageBoxKind.Error, ActiveWindow.HideCommand());
            }

            _instanceStep = await DB.InstanceSteps.AsNoTracking().FirstOrDefaultAsync(s => s.ID == _task.InstanceStepID);
        }

        #endregion

        #region Page_Load

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack || _task == null || Instance == null)
            {
                return;
            }

            labTitle.Text = Instance.Title;
            labDefinition.Text = Instance.DefinitionName;
            labCreator.Text = Instance.CreatorName;
            labStep.Text = _task.StepName;
            labParameters.Text = Instance.ParameterText;
            labCondition.Text = _instanceStep == null
                ? "无条件"
                : String.Format("{0}；部门条件：{1}", _instanceStep.ConditionText, _instanceStep.DeptConditionText);
            tbxContent.Text = Instance.Content;
        }

        #endregion

        #region Events

        protected async Task btnApprove_ClickAsync(object sender, EventArgs e)
        {
            await HandleAsync(true);
        }

        protected async Task btnReject_ClickAsync(object sender, EventArgs e)
        {
            await HandleAsync(false);
        }

        private async Task HandleAsync(bool approve)
        {
            int? identityID = CurrentUserID;
            if (identityID == null || _task == null)
            {
                return;
            }

            string comment = tbxComment.Text == null ? String.Empty : tbxComment.Text.Trim();

            WorkflowOperationResult result = approve
                ? await Engine.ApproveAsync(_task.ID, identityID.Value, comment)
                : await Engine.RejectAsync(_task.ID, identityID.Value, comment);

            if (!result.Success)
            {
                Alert.Show(result.Message, MessageBoxKind.Error);
                return;
            }

            // 关闭本窗体（触发窗体的关闭事件，父页面会刷新列表）
            ActiveWindow.HidePostBack();
        }

        #endregion
    }
}
