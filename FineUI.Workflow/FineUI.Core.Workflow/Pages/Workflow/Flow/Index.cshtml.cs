using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages.Flow
{
    public partial class IndexModel : WfAuthorizedPageBase
    {
        public List<WorkflowDefinition> Definitions { get; set; }

        protected async Task Page_LoadAsync(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            bool isAdministrator = await IsAdministratorAsync();

            btnNew.Enabled = isAdministrator;
            Grid1.FindCommand("Edit").Enabled = isAdministrator;
            Grid1.FindCommand("Delete").Enabled = isAdministrator;

            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            Definitions = await DefinitionService.GetListAsync();

            Grid1.DataSource = Definitions;
            Grid1.DataBind();
        }

        #region Events

        protected async Task Window1_CloseAsync(object sender, WindowCloseEventArgs e)
        {
            await LoadDataAsync();
        }

        protected async Task Grid1_DeleteAsync(object sender, GridCommandEventArgs e)
        {
            try
            {
                await DefinitionService.DeleteAsync(Convert.ToInt32(e.RowID));
                Alert.ShowInTop("流程已删除。");
            }
            catch (WorkflowException ex)
            {
                Alert.ShowInTop(ex.Message, MessageBoxKind.Error);
            }

            await LoadDataAsync();
        }

        #endregion
    }
}
