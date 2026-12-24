using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages.Tasks
{
    public partial class NewModel : WfAuthorizedPageBase
    {
        protected async Task Page_LoadAsync(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            List<WorkflowDefinition> definitions = await DB.Definitions
                .AsNoTracking()
                .Where(d => d.Enabled)
                .OrderBy(d => d.Name)
                .ToListAsync();

            ddlDefinition.DataSource = definitions;
            ddlDefinition.DataTextField = "Name";
            ddlDefinition.DataValueField = "ID";
            ddlDefinition.DataBind();

            if (definitions.Count == 0)
            {
                btnSubmit.Enabled = false;
                Alert.Show("还没有可用的审批流程，请先在「流程管理」中配置流程。");
            }
            else
            {
                ddlDefinition.SelectedValue = definitions[0].ID.ToString();
                SetParameterLabels(definitions[0]);
            }
        }

        /// <summary>按流程定义显示两个通用参数的名称（如「请假天数」），用于绑定业务表单字段</summary>
        private void SetParameterLabels(WorkflowDefinition definition)
        {
            tbxParameter1.Label = String.IsNullOrEmpty(definition.Parameter1Name) ? "参数1" : definition.Parameter1Name;
            tbxParameter2.Label = String.IsNullOrEmpty(definition.Parameter2Name) ? "参数2" : definition.Parameter2Name;

            tbxParameter1.EmptyText = "可选，用于流程中的进入条件判断";
            tbxParameter2.EmptyText = String.IsNullOrEmpty(definition.Parameter2Name)
                ? "可选"
                : String.Format("留空时按「{0}」比较", definition.Parameter2Name);
        }

        protected async Task ddlDefinition_SelectedIndexChangedAsync(object sender, EventArgs e)
        {
            int definitionID;
            if (int.TryParse(ddlDefinition.SelectedValue, out definitionID) && definitionID > 0)
            {
                WorkflowDefinition definition = await DB.Definitions.AsNoTracking().FirstOrDefaultAsync(d => d.ID == definitionID);
                if (definition != null)
                {
                    SetParameterLabels(definition);
                }
            }
        }

        protected async Task btnSubmit_ClickAsync(object sender, EventArgs e)
        {
            int? identityID = CurrentUserID;
            if (identityID == null)
            {
                return;
            }

            int definitionID;
            if (!int.TryParse(ddlDefinition.SelectedValue, out definitionID) || definitionID <= 0)
            {
                Alert.Show("请选择审批流程！");
                return;
            }

            string title = tbxTitle.Text.Trim();
            if (title.Length == 0)
            {
                Alert.Show("请输入任务标题！");
                return;
            }

            try
            {
                await Engine.StartAsync(new WorkflowStartRequest
                {
                    DefinitionID = definitionID,
                    Title = title,
                    Content = tbxContent.Text.Trim(),
                    CreatorID = identityID.Value,
                    Parameter1 = tbxParameter1.Text.Trim(),
                    Parameter2 = tbxParameter2.Text.Trim()
                });

                FineUI.Core.PageContext.Redirect("/Workflow/Tasks/MyInitiated");
            }
            catch (WorkflowException ex)
            {
                Alert.Show(ex.Message);
            }
        }
    }
}
