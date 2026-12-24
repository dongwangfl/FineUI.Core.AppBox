using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow.Pages.Flow
{
    public partial class StepEditModel : WfAuthorizedPageBase
    {
        private int _definitionID;
        private int _stepID;
        private WorkflowStep _step;

        #region Page_Init

        public async Task Page_InitAsync(object sender, EventArgs e)
        {
            _stepID = GetQueryInt("stepId");
            _definitionID = GetQueryInt("definitionId");

            if (_stepID > 0)
            {
                _step = await DB.Steps.AsNoTracking().FirstOrDefaultAsync(s => s.ID == _stepID);
                if (_step == null)
                {
                    FineUI.Core.PageContext.AbortPage("步骤不存在！", ActiveWindow.HideCommand());
                    return;
                }
                _definitionID = _step.DefinitionID;
            }

            if (_definitionID <= 0)
            {
                FineUI.Core.PageContext.AbortPage("流程不存在！", ActiveWindow.HideCommand());
                return;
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

            IReadOnlyList<WorkflowRoleInfo> roles = await UserDirectory.GetRolesAsync();
            IReadOnlyList<WorkflowUserInfo> users = await UserDirectory.GetUsersAsync();
            IReadOnlyList<WorkflowDeptInfo> depts = await UserDirectory.GetDepartmentsAsync();

            ddlRoles.DataSource = roles.ToList();
            ddlRoles.DataTextField = "Name";
            ddlRoles.DataValueField = "Name";
            ddlRoles.DataBind();

            ddlUsers.DataSource = users.ToList();
            ddlUsers.DataTextField = "DisplayText";
            ddlUsers.DataValueField = "ID";
            ddlUsers.DataBind();

            // 部门条件：可指定一个部门，留空时只与发起人所在部门比较
            List<WorkflowDeptInfo> deptList = depts.ToList();
            deptList.Insert(0, new WorkflowDeptInfo { ID = 0, Name = "（不指定）" });
            ddlDeptConditionDept.DataSource = deptList;
            ddlDeptConditionDept.DataTextField = "Name";
            ddlDeptConditionDept.DataValueField = "ID";
            ddlDeptConditionDept.DataBind();

            WorkflowDefinition definition = await DB.Definitions.AsNoTracking().FirstOrDefaultAsync(d => d.ID == _definitionID);
            if (definition != null)
            {
                labParameterHint.Text = String.Format("参数1：{0}；参数2：{1}。发起任务时填写参数值，未填时按名称字面量比较。",
                    String.IsNullOrEmpty(definition.Parameter1Name) ? "参数1" : definition.Parameter1Name,
                    String.IsNullOrEmpty(definition.Parameter2Name) ? "参数2" : definition.Parameter2Name);
            }

            if (_step != null)
            {
                tbxName.Text = _step.Name;
                tbxRemark.Text = _step.Remark;
                ddlApproverType.SelectedValue = ((int)_step.ApproverType).ToString();
                ddlApproveMode.SelectedValue = ((int)_step.ApproveMode).ToString();
                ddlParameterCount.SelectedValue = _step.ParameterCount.ToString();
                ddlConditionOperator.SelectedValue = ((int)_step.ConditionOperator).ToString();
                ddlDeptConditionType.SelectedValue = ((int)_step.DeptConditionType).ToString();
                ddlDeptConditionDept.SelectedValue = (_step.DeptConditionDeptID ?? 0).ToString();

                if (_step.ApproverType == WorkflowApproverType.Role && !String.IsNullOrEmpty(_step.RoleNames))
                {
                    ddlRoles.SelectedValueArray = _step.RoleNames.Split(',');
                }
                else if (_step.ApproverType == WorkflowApproverType.User && !String.IsNullOrEmpty(_step.UserIDs))
                {
                    ddlUsers.SelectedValueArray = _step.UserIDs.Split(',');
                }
            }
            else
            {
                ddlApproverType.SelectedValue = ((int)WorkflowApproverType.Role).ToString();
                ddlApproveMode.SelectedValue = ((int)WorkflowApproveMode.Any).ToString();
                ddlParameterCount.SelectedValue = "0";
                ddlConditionOperator.SelectedValue = ((int)WorkflowConditionOperator.None).ToString();
                ddlDeptConditionType.SelectedValue = ((int)WorkflowDeptConditionType.None).ToString();
                ddlDeptConditionDept.SelectedValue = "0";
            }

            UpdateApproverFields(ddlApproverType.SelectedValue == ((int)WorkflowApproverType.Role).ToString());
            UpdateConditionFields();

            btnSave.Enabled = await IsAdministratorAsync();
        }

        #endregion

        #region Events

        protected Task ddlApproverType_SelectedIndexChangedAsync(object sender, EventArgs e)
        {
            UpdateApproverFields(ddlApproverType.SelectedValue == ((int)WorkflowApproverType.Role).ToString());

            return Task.CompletedTask;
        }

        protected Task ddlParameterCount_SelectedIndexChangedAsync(object sender, EventArgs e)
        {
            UpdateConditionFields();

            return Task.CompletedTask;
        }

        private void UpdateApproverFields(bool isRole)
        {
            ddlRoles.Hidden = !isRole;
            ddlUsers.Hidden = isRole;
        }

        /// <summary>使用参数时才能选操作符；部门下拉始终可选（不指定部门表示只与发起人部门比较）</summary>
        private void UpdateConditionFields()
        {
            int parameterCount;
            if (!int.TryParse(ddlParameterCount.SelectedValue, out parameterCount))
            {
                parameterCount = 0;
            }

            ddlConditionOperator.Enabled = parameterCount > 0;
        }

        protected async Task btnSave_ClickAsync(object sender, EventArgs e)
        {
            if (!await IsAdministratorAsync())
            {
                Alert.Show("只有管理员可以维护流程定义。", MessageBoxKind.Error);
                return;
            }

            try
            {
                WorkflowApproverType approverType = ddlApproverType.SelectedValue == ((int)WorkflowApproverType.User).ToString()
                    ? WorkflowApproverType.User
                    : WorkflowApproverType.Role;

                WorkflowApproveMode approveMode = ddlApproveMode.SelectedValue == ((int)WorkflowApproveMode.All).ToString()
                    ? WorkflowApproveMode.All
                    : WorkflowApproveMode.Any;

                int parameterCount = Convert.ToInt32(ddlParameterCount.SelectedValue);
                WorkflowConditionOperator conditionOperator = (WorkflowConditionOperator)Convert.ToInt32(ddlConditionOperator.SelectedValue);
                WorkflowDeptConditionType deptConditionType = (WorkflowDeptConditionType)Convert.ToInt32(ddlDeptConditionType.SelectedValue);

                int deptID = Convert.ToInt32(ddlDeptConditionDept.SelectedValue);
                string deptName = String.Empty;
                if (deptConditionType != WorkflowDeptConditionType.None && deptID > 0)
                {
                    IReadOnlyList<WorkflowDeptInfo> depts = await UserDirectory.GetDepartmentsAsync();
                    WorkflowDeptInfo dept = depts.FirstOrDefault(d => d.ID == deptID);
                    deptName = dept == null ? String.Empty : dept.Name;
                }

                await DefinitionService.SaveStepAsync(_definitionID, _stepID, tbxName.Text, approverType,
                    ddlRoles.SelectedValueArray, ddlUsers.SelectedValueArray, approveMode, tbxRemark.Text,
                    parameterCount, conditionOperator, deptConditionType, deptID > 0 ? (int?)deptID : null, deptName);

                // 关闭本窗体（触发窗体的关闭事件）
                ActiveWindow.HidePostBack();
            }
            catch (WorkflowException ex)
            {
                Alert.Show(ex.Message);
            }
        }

        #endregion
    }
}
