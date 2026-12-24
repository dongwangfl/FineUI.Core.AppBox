using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages.Tasks
{
    public partial class QueryModel : WfAuthorizedPageBase
    {
        public List<WorkflowInstance> Instances { get; set; }

        protected async Task Page_LoadAsync(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ddlStatus.SelectedValue = "0";
                ddlGridPageSize.SelectedValue = Grid1.PageSize.ToString();

                await LoadDataAsync();
            }
        }

        private async Task LoadDataAsync()
        {
            IQueryable<WorkflowInstance> q = DB.Instances;

            string searchText = tbxSearch.Text == null ? String.Empty : tbxSearch.Text.Trim();
            if (searchText.Length > 0)
            {
                q = q.Where(i => i.Title.Contains(searchText)
                    || i.DefinitionName.Contains(searchText)
                    || i.CreatorName.Contains(searchText));
            }

            int status;
            if (int.TryParse(ddlStatus.SelectedValue, out status) && status > 0)
            {
                WorkflowInstanceStatus instanceStatus = (WorkflowInstanceStatus)status;
                q = q.Where(i => i.Status == instanceStatus);
            }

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

        protected async Task ddlStatus_SelectedIndexChangedAsync(object sender, EventArgs e)
        {
            await LoadDataAsync();
        }

        protected async Task btnSearch_ClickAsync(object sender, EventArgs e)
        {
            await LoadDataAsync();
        }

        protected async Task tbxSearch_SearchAsync(object sender, EventArgs e)
        {
            await LoadDataAsync();
        }

        #endregion
    }
}
