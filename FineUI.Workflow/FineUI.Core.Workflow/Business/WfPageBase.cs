using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 工作流页面基类。登录由宿主项目（AppBox）统一负责，本模块不提供登录页；
    /// 当前用户信息从宿主写入的身份 Cookie 中读取（AppBox 写入 UserID、UserName 两个 Claim）。
    /// </summary>
    public class WfPageBase : FineUIPageBase
    {
        #region DB

        private WorkflowDbContext _db;

        /// <summary>每个请求共享一个数据库上下文实例</summary>
        protected WorkflowDbContext DB
        {
            get
            {
                if (_db == null)
                {
                    _db = GetDbConnection();
                }
                return _db;
            }
        }

        public static WorkflowDbContext GetDbConnection()
        {
            return FineUI.Core.PageContext.GetRequestService<WorkflowDbContext>();
        }

        /// <summary>流程引擎（发起、审批、驳回、撤销）</summary>
        protected IWorkflowEngine Engine
        {
            get { return FineUI.Core.PageContext.GetRequestService<IWorkflowEngine>(); }
        }

        /// <summary>流程定义维护服务（流程管理页面使用）</summary>
        protected WorkflowDefinitionService DefinitionService
        {
            get { return FineUI.Core.PageContext.GetRequestService<WorkflowDefinitionService>(); }
        }

        /// <summary>用户目录（角色、人员下拉框的数据来源，由宿主项目实现）</summary>
        protected IWorkflowUserDirectory UserDirectory
        {
            get { return FineUI.Core.PageContext.GetRequestService<IWorkflowUserDirectory>(); }
        }

        private WorkflowOptions Options
        {
            get { return FineUI.Core.PageContext.GetRequestService<WorkflowOptions>(); }
        }

        #endregion

        #region 查询参数

        protected int GetQueryInt(string name, int defaultValue = 0)
        {
            string value = Request.Query[name];
            int result;
            if (!String.IsNullOrEmpty(value) && int.TryParse(value, out result))
            {
                return result;
            }
            return defaultValue;
        }

        #endregion

        #region 当前登录用户

        protected bool IsAuthenticated
        {
            get { return User.Identity != null && User.Identity.IsAuthenticated; }
        }

        protected string CurrentUserName
        {
            get
            {
                if (!IsAuthenticated)
                {
                    return null;
                }

                System.Security.Claims.Claim claim = User.Claims.FirstOrDefault(x => x.Type == "UserName");
                return claim == null ? User.Identity.Name : claim.Value;
            }
        }

        protected string CurrentUserDisplayName
        {
            get
            {
                if (!IsAuthenticated)
                {
                    return null;
                }

                System.Security.Claims.Claim claim = User.Claims.FirstOrDefault(x => x.Type == "DisplayName");
                return claim == null ? CurrentUserName : claim.Value;
            }
        }

        protected int? CurrentUserID
        {
            get
            {
                if (!IsAuthenticated)
                {
                    return null;
                }

                System.Security.Claims.Claim claim = User.Claims.FirstOrDefault(x => x.Type == "UserID");
                int userID;
                if (claim != null && int.TryParse(claim.Value, out userID))
                {
                    return userID;
                }
                return null;
            }
        }

        #endregion

        #region 是否流程管理员

        /// <summary>
        /// 是否具备流程管理权限：admin 账号，或者当前用户所属角色包含 Workflow:AdministratorRoleNames 中的角色。
        /// 角色信息来自宿主的用户目录（IWorkflowUserDirectory），因此模块不依赖宿主的角色表结构。
        /// </summary>
        protected async Task<bool> IsAdministratorAsync()
        {
            if (!IsAuthenticated)
            {
                return false;
            }

            if (String.Equals(CurrentUserName, "admin", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            int? userID = CurrentUserID;
            WorkflowOptions options = Options;
            if (userID == null || options == null)
            {
                return false;
            }

            WorkflowUserInfo user = await UserDirectory.FindUserAsync(userID.Value);
            if (user == null || user.RoleNames == null)
            {
                return false;
            }

            return options.AdministratorRoleNames.Any(role =>
                user.RoleNames.Any(name => String.Equals(name, role, StringComparison.OrdinalIgnoreCase)));
        }

        #endregion

        #region 主题

        /// <summary>
        /// 与宿主保持同一套主题：宿主切换主题后会写入 Theme Cookie，这里读取后应用到本页，
        /// 避免 iframe 内的工作流页面与主框架配色不一致。
        /// </summary>
        public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
            base.OnPageHandlerExecuting(context);

            if (context.Result != null)
            {
                return;
            }

            string themeName = Request.Cookies["Theme"];
            if (String.IsNullOrEmpty(themeName))
            {
                return;
            }

            Theme theme;
            if (Enum.TryParse(themeName, true, out theme) && Enum.IsDefined(typeof(Theme), theme))
            {
                PageManager.Instance.CustomTheme = String.Empty;
                PageManager.Instance.Theme = theme;
            }
            else
            {
                PageManager.Instance.CustomTheme = themeName;
            }
        }

        #endregion

        #region 版本号

        protected string GetProductVersion()
        {
            Version version = Assembly.GetExecutingAssembly().GetName().Version;
            return String.Format("{0}.{1}.{2}", version.Major, version.Minor, version.Build);
        }

        #endregion
    }

    /// <summary>
    /// 需要登录的页面基类。未登录时由宿主项目的 Cookie 认证跳转到登录页。
    /// </summary>
    [Authorize]
    public class WfAuthorizedPageBase : WfPageBase
    {
    }
}
