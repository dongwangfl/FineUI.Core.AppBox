using System.Collections.Generic;
using System.Threading.Tasks;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 用户目录：工作流模块获取「用户、角色、角色成员」的唯一入口。
    ///
    /// 与其它项目结合时，只需实现本接口并在 Startup 中替换注册即可，
    /// 例如把 AppBox 的 Users/Roles 表转换成 WorkflowUserInfo 返回，
    /// 工作流模块无需改动任何代码。
    /// </summary>
    public interface IWorkflowUserDirectory
    {
        /// <summary>按用户标识取用户</summary>
        Task<WorkflowUserInfo> FindUserAsync(int userID);

        /// <summary>按登录账号取用户</summary>
        Task<WorkflowUserInfo> FindUserByNameAsync(string userName);

        /// <summary>取角色下的所有启用用户（按角色名称匹配）</summary>
        Task<IReadOnlyList<WorkflowUserInfo>> GetUsersByRoleNamesAsync(IEnumerable<string> roleNames);

        /// <summary>按用户标识批量取用户</summary>
        Task<IReadOnlyList<WorkflowUserInfo>> GetUsersByIdsAsync(IEnumerable<int> userIDs);

        /// <summary>取所有角色</summary>
        Task<IReadOnlyList<WorkflowRoleInfo>> GetRolesAsync();

        /// <summary>取所有部门（步骤的按部门条件使用）</summary>
        Task<IReadOnlyList<WorkflowDeptInfo>> GetDepartmentsAsync();

        /// <summary>取所有启用用户</summary>
        Task<IReadOnlyList<WorkflowUserInfo>> GetUsersAsync();
    }
}
