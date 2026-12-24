using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages.Flow
{
    public partial class DefinitionEditModel : WfAuthorizedPageBase
    {
        public int DefinitionID { get; private set; }

        public WorkflowDefinition Definition { get; private set; }

        public List<WorkflowStep> Steps { get; set; }

        #region Page_Init

        public async Task Page_InitAsync(object sender, EventArgs e)
        {
            Steps = new List<WorkflowStep>();

            DefinitionID = GetQueryInt("id");

            // Page_Init 阶段页面控件尚未创建，这里只准备数据，绑定放到 Page_Load
            Definition = await DefinitionService.GetAsync(DefinitionID);
            if (Definition == null)
            {
                FineUI.Core.PageContext.AbortPage("流程不存在！", ActiveWindow.HideCommand());
            }
        }

        #endregion

        #region Page_Load

        protected async Task Page_LoadAsync(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            if (Definition == null)
            {
                return;
            }

            tbxCode.Text = Definition.Code;
            tbxName.Text = Definition.Name;
            tbxCategory.Text = Definition.Category;
            tbxDescription.Text = Definition.Description;
            tbxParameter1Name.Text = Definition.Parameter1Name;
            tbxParameter2Name.Text = Definition.Parameter2Name;
            cbxEnabled.Checked = Definition.Enabled;

            bool isAdministrator = await IsAdministratorAsync();

            btnSave.Enabled = isAdministrator;
            btnAddStep.Enabled = isAdministrator;
            Grid1.FindCommand("Up").Enabled = isAdministrator;
            Grid1.FindCommand("Down").Enabled = isAdministrator;
            Grid1.FindCommand("Edit").Enabled = isAdministrator;
            Grid1.FindCommand("Delete").Enabled = isAdministrator;

            await LoadStepsAsync();
        }

        private async Task LoadStepsAsync()
        {
            // 「结束」步骤由系统维护（无条件、无审批人），不在步骤列表中展示和编辑
            Steps = await DB.Steps.AsNoTracking()
                .Where(s => s.DefinitionID == DefinitionID && !s.IsEndStep)
                .OrderBy(s => s.StepIndex)
                .ToListAsync();

            Grid1.DataSource = Steps;
            Grid1.DataBind();
        }

        #endregion

        #region Events

        protected async Task btnSave_ClickAsync(object sender, EventArgs e)
        {
            if (!await IsAdministratorAsync())
            {
                Alert.Show("只有管理员可以维护流程定义。", MessageBoxKind.Error);
                return;
            }

            try
            {
                await DefinitionService.UpdateAsync(DefinitionID, tbxName.Text, tbxCategory.Text, tbxDescription.Text, cbxEnabled.Checked,
                    tbxParameter1Name.Text, tbxParameter2Name.Text);
                Alert.ShowInTop("流程信息已保存。");
            }
            catch (WorkflowException ex)
            {
                Alert.ShowInTop(ex.Message, MessageBoxKind.Error);
            }
        }

        protected async Task Grid1_UpAsync(object sender, GridCommandEventArgs e)
        {
            await MoveStepAsync(Convert.ToInt32(e.RowID), true);
        }

        protected async Task Grid1_DownAsync(object sender, GridCommandEventArgs e)
        {
            await MoveStepAsync(Convert.ToInt32(e.RowID), false);
        }

        private async Task MoveStepAsync(int stepID, bool moveUp)
        {
            try
            {
                await DefinitionService.MoveStepAsync(stepID, moveUp);
            }
            catch (WorkflowException ex)
            {
                Alert.ShowInTop(ex.Message, MessageBoxKind.Error);
            }

            await LoadStepsAsync();
        }

        protected async Task Grid1_DeleteAsync(object sender, GridCommandEventArgs e)
        {
            try
            {
                await DefinitionService.DeleteStepAsync(Convert.ToInt32(e.RowID));
                Alert.ShowInTop("步骤已删除。");
            }
            catch (WorkflowException ex)
            {
                Alert.ShowInTop(ex.Message, MessageBoxKind.Error);
            }

            await LoadStepsAsync();
        }

        protected async Task Window1_CloseAsync(object sender, WindowCloseEventArgs e)
        {
            await LoadStepsAsync();
        }

        #endregion
    }
}
