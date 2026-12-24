using System;
using System.Threading.Tasks;

using FineUI.Core;

namespace FineUI.Core.Workflow.Pages.Flow
{
    public partial class DefinitionNewModel : WfAuthorizedPageBase
    {
        protected async Task btnSaveClose_ClickAsync(object sender, EventArgs e)
        {
            if (!await IsAdministratorAsync())
            {
                Alert.Show("只有管理员可以维护流程定义。", MessageBoxKind.Error);
                return;
            }

            try
            {
                await DefinitionService.CreateAsync(tbxCode.Text, tbxName.Text, tbxCategory.Text, tbxDescription.Text,
                    tbxParameter1Name.Text, tbxParameter2Name.Text);

                // 关闭本窗体（触发窗体的关闭事件）
                ActiveWindow.HidePostBack();
            }
            catch (WorkflowException ex)
            {
                Alert.Show(ex.Message);
            }
        }
    }
}
