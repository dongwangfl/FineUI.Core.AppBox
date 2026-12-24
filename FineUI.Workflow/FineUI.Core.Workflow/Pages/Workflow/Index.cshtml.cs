using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages
{
    public partial class IndexModel : WfAuthorizedPageBase
    {
        public int PendingCount { get; set; }

        public int HandledCount { get; set; }

        public int InitiatedCount { get; set; }

        public int RunningCount { get; set; }

        public List<WorkflowTask> Tasks { get; set; }

        protected async Task Page_LoadAsync(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            Tasks = new List<WorkflowTask>();

            int? identityID = CurrentUserID;
            if (identityID == null)
            {
                Grid1.DataSource = Tasks;
                Grid1.DataBind();
                return;
            }

            int userID = identityID.Value;

            PendingCount = await DB.Tasks.CountAsync(t => t.ApproverID == userID && t.Status == WorkflowTaskStatus.Pending);
            HandledCount = await DB.Tasks.CountAsync(t => t.ApproverID == userID
                && (t.Status == WorkflowTaskStatus.Approved || t.Status == WorkflowTaskStatus.Rejected));
            InitiatedCount = await DB.Instances.CountAsync(i => i.CreatorID == userID);
            RunningCount = await DB.Instances.CountAsync(i => i.CreatorID == userID && i.Status == WorkflowInstanceStatus.Running);

            Tasks = await DB.Tasks
                .Include(t => t.Instance)
                .AsNoTracking()
                .Where(t => t.ApproverID == userID && t.Status == WorkflowTaskStatus.Pending)
                .OrderByDescending(t => t.AssignedAt)
                .Take(5)
                .ToListAsync();

            Grid1.DataSource = Tasks;
            Grid1.DataBind();
        }
    }
}
