using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages.Tasks
{
    public partial class MyInitiatedModel : WfAuthorizedPageBase
    {
        public List<WorkflowInstance> Instances { get; set; }

        protected async Task Page_LoadAsync(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ddlGridPageSize.SelectedValue = Grid1.PageSize.ToString();

                await LoadDataAsync();
            }
        }

        private async Task LoadDataAsync()
        {
            Instances = new List<WorkflowInstance>();

            int? identityID = CurrentUserID;
            if (identityID == null)
            {
                Grid1.DataSource = Instances;
                Grid1.DataBind();
                return;
            }

            int userID = identityID.Value;

            IQueryable<WorkflowInstance> q = DB.Instances.Where(i => i.CreatorID == userID);

            Grid1.RecordCount = await q.CountAsync();

            Instances = await q.SortAndPageAsync(Grid1);

            Grid1.DataSource = Instances;
            Grid1.DataBind();
        }

        #region Events

        protected async Task Window1_CloseAsync(object sender, WindowCloseEventArgs e)
        {
            await LoadDataAsync();
        }

        protected async Task Grid1_PageIndexChangedAsync(object sender, GridPageEventArgs e)
        {
            await LoadDataAsync();
        }

        protected async Task ddlGridPageSize_SelectedIndexChangedAsync(object sender, EventArgs e)
        {
            Grid1.PageSize = Convert.ToInt32(ddlGridPageSize.SelectedValue);

            await LoadDataAsync();
        }

        protected async Task Grid1_CancelAsync(object sender, GridCommandEventArgs e)
        {
            int? identityID = CurrentUserID;
            if (identityID == null)
            {
                return;
            }

            int instanceID = Convert.ToInt32(e.RowID);

            WorkflowOperationResult result = await Engine.CancelAsync(instanceID, identityID.Value, "发起人撤销");

            if (result.Success)
            {
                Alert.ShowInTop(result.Message);
            }
            else
            {
                Alert.ShowInTop(result.Message, MessageBoxKind.Error);
            }

            await LoadDataAsync();
        }

        #endregion
    }
}
