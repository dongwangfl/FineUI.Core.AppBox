using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages.Tasks
{
    public partial class MyTasksModel : WfAuthorizedPageBase
    {
        public List<WorkflowTask> Tasks { get; set; }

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
            Tasks = new List<WorkflowTask>();

            int? identityID = CurrentUserID;
            if (identityID == null)
            {
                Grid1.DataSource = Tasks;
                Grid1.DataBind();
                return;
            }

            int userID = identityID.Value;

            IQueryable<WorkflowTask> q = DB.Tasks
                .Include(t => t.Instance)
                .Where(t => t.ApproverID == userID && t.Status == WorkflowTaskStatus.Pending);

            Grid1.RecordCount = await q.CountAsync();

            Tasks = await q.SortAndPageAsync(Grid1);

            Grid1.DataSource = Tasks;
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

        #endregion
    }
}
