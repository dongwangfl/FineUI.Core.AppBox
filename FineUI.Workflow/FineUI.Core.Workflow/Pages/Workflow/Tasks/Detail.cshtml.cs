using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages.Tasks
{
    public partial class DetailModel : WfAuthorizedPageBase
    {
        public WorkflowInstance Instance { get; private set; }

        public List<WorkflowInstanceStep> Steps { get; set; }

        public List<WorkflowHistory> Histories { get; set; }

        #region Page_Init

        public async Task Page_InitAsync(object sender, EventArgs e)
        {
            Steps = new List<WorkflowInstanceStep>();
            Histories = new List<WorkflowHistory>();

            int instanceID = GetQueryInt("id");

            Instance = await DB.Instances.AsNoTracking().FirstOrDefaultAsync(i => i.ID == instanceID);
            if (Instance == null)
            {
                FineUI.Core.PageContext.AbortPage("审批任务不存在！", ActiveWindow.HideCommand());
                return;
            }

            Steps = await DB.InstanceSteps.AsNoTracking()
                .Where(s => s.InstanceID == instanceID)
                .OrderBy(s => s.StepIndex)
                .ToListAsync();

            Histories = await DB.Histories.AsNoTracking()
                .Where(h => h.InstanceID == instanceID)
                .OrderBy(h => h.ActionTime)
                .ToListAsync();
        }

        #endregion

        #region Page_Load

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack || Instance == null)
            {
                return;
            }

            labTitle.Text = Instance.Title;
            labDefinition.Text = Instance.DefinitionName;
            labCreator.Text = Instance.CreatorName;
            labStatus.Text = Instance.StatusText;
            labCurrentStep.Text = String.IsNullOrEmpty(Instance.CurrentStepName) ? "（无）" : Instance.CurrentStepName;
            labCreatedAt.Text = Instance.CreatedAtText;
            labFinishedAt.Text = String.IsNullOrEmpty(Instance.FinishedAtText) ? "（未结束）" : Instance.FinishedAtText;
            labBusiness.Text = String.IsNullOrEmpty(Instance.BusinessType)
                ? "（无）"
                : String.Format("{0} / {1}", Instance.BusinessType, Instance.BusinessKey);
            labParameters.Text = Instance.ParameterText;
            tbxContent.Text = Instance.Content;

            Grid1.DataSource = Steps;
            Grid1.DataBind();

            Grid2.DataSource = Histories;
            Grid2.DataBind();
        }

        #endregion
    }
}
