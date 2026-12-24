using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 审批人解析：根据步骤配置得到实际的审批人列表。
    /// 需要更多审批人规则（如「部门主管」「发起人上级」）时，实现本接口即可，不需要改流程引擎。
    /// </summary>
    public interface IWorkflowApproverResolver
    {
        Task<IReadOnlyList<WorkflowUserInfo>> ResolveAsync(WorkflowApproverType approverType, string roleNames, string userIDs);
    }

    /// <summary>
    /// 默认解析规则：按角色（角色名称，逗号分隔）或指定人员（用户标识，逗号分隔）。
    /// </summary>
    public class DefaultWorkflowApproverResolver : IWorkflowApproverResolver
    {
        private readonly IWorkflowUserDirectory _users;

        public DefaultWorkflowApproverResolver(IWorkflowUserDirectory users)
        {
            _users = users;
        }

        public async Task<IReadOnlyList<WorkflowUserInfo>> ResolveAsync(WorkflowApproverType approverType, string roleNames, string userIDs)
        {
            if (approverType == WorkflowApproverType.User)
            {
                List<int> ids = Split(userIDs)
                    .Select(value =>
                    {
                        int id;
                        return int.TryParse(value, out id) ? id : 0;
                    })
                    .Where(id => id > 0)
                    .Distinct()
                    .ToList();

                if (ids.Count == 0)
                {
                    return new List<WorkflowUserInfo>();
                }

                IReadOnlyList<WorkflowUserInfo> users = await _users.GetUsersByIdsAsync(ids);
                return users.Where(u => u.Enabled).ToList();
            }

            List<string> roles = Split(roleNames);
            if (roles.Count == 0)
            {
                return new List<WorkflowUserInfo>();
            }

            IReadOnlyList<WorkflowUserInfo> roleUsers = await _users.GetUsersByRoleNamesAsync(roles);
            return roleUsers.Where(u => u.Enabled).ToList();
        }

        private static List<string> Split(string value)
        {
            if (String.IsNullOrWhiteSpace(value))
            {
                return new List<string>();
            }

            return value.Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(v => v.Trim())
                .Where(v => v.Length > 0)
                .Distinct()
                .ToList();
        }
    }
}
