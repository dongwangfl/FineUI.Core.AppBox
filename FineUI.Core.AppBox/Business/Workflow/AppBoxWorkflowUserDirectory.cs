using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core.Workflow;

using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.AppBox
{
    /// <summary>
    /// 工作流模块的用户目录：把 AppBox 的 Users / Roles 表转换成工作流模块认识的
    /// WorkflowUserInfo / WorkflowRoleInfo。
    ///
    /// 这是「工作流模块」与「AppBox 用户体系」之间唯一的适配代码：
    /// 工作流库不保存用户，审批人、角色成员、人员下拉框的数据都来自 AppBox 主库。
    /// 换成其它系统的用户表时，只需另写一个 IWorkflowUserDirectory 实现。
    /// </summary>
    public class AppBoxWorkflowUserDirectory : IWorkflowUserDirectory
    {
        private readonly AppBoxContext _db;

        public AppBoxWorkflowUserDirectory(AppBoxContext db)
        {
            _db = db;
        }

        public async Task<WorkflowUserInfo> FindUserAsync(int userID)
        {
            User user = await _db.Users.Include(u => u.Roles).Include(u => u.Dept).AsNoTracking()
                .FirstOrDefaultAsync(u => u.ID == userID);

            return ToInfo(user);
        }

        public async Task<WorkflowUserInfo> FindUserByNameAsync(string userName)
        {
            if (String.IsNullOrWhiteSpace(userName))
            {
                return null;
            }

            string name = userName.Trim();
            User user = await _db.Users.Include(u => u.Roles).Include(u => u.Dept).AsNoTracking()
                .FirstOrDefaultAsync(u => u.Name == name);

            return ToInfo(user);
        }

        public async Task<IReadOnlyList<WorkflowUserInfo>> GetUsersByRoleNamesAsync(IEnumerable<string> roleNames)
        {
            List<string> names = Normalize(roleNames);
            if (names.Count == 0)
            {
                return new List<WorkflowUserInfo>();
            }

            List<User> users = await _db.Users.Include(u => u.Roles).Include(u => u.Dept).AsNoTracking()
                .Where(u => u.Enabled && u.Roles.Any(r => names.Contains(r.Name)))
                .OrderBy(u => u.ID)
                .ToListAsync();

            return users.Select(ToInfo).ToList();
        }

        public async Task<IReadOnlyList<WorkflowUserInfo>> GetUsersByIdsAsync(IEnumerable<int> userIDs)
        {
            List<int> ids = (userIDs ?? Enumerable.Empty<int>()).Distinct().ToList();
            if (ids.Count == 0)
            {
                return new List<WorkflowUserInfo>();
            }

            List<User> users = await _db.Users.Include(u => u.Roles).Include(u => u.Dept).AsNoTracking()
                .Where(u => ids.Contains(u.ID))
                .OrderBy(u => u.ID)
                .ToListAsync();

            return users.Select(ToInfo).ToList();
        }

        public async Task<IReadOnlyList<WorkflowRoleInfo>> GetRolesAsync()
        {
            List<Role> roles = await _db.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync();

            return roles.Select(r => new WorkflowRoleInfo { ID = r.ID, Name = r.Name }).ToList();
        }

        public async Task<IReadOnlyList<WorkflowDeptInfo>> GetDepartmentsAsync()
        {
            List<Dept> depts = await _db.Depts.AsNoTracking().OrderBy(d => d.SortIndex).ThenBy(d => d.ID).ToListAsync();

            return depts.Select(d => new WorkflowDeptInfo { ID = d.ID, Name = d.Name }).ToList();
        }

        public async Task<IReadOnlyList<WorkflowUserInfo>> GetUsersAsync()
        {
            List<User> users = await _db.Users.Include(u => u.Roles).Include(u => u.Dept).AsNoTracking()
                .Where(u => u.Enabled)
                .OrderBy(u => u.ID)
                .ToListAsync();

            return users.Select(ToInfo).ToList();
        }

        private static List<string> Normalize(IEnumerable<string> values)
        {
            return (values ?? Enumerable.Empty<string>())
                .Where(v => !String.IsNullOrWhiteSpace(v))
                .Select(v => v.Trim())
                .Distinct()
                .ToList();
        }

        private static WorkflowUserInfo ToInfo(User user)
        {
            if (user == null)
            {
                return null;
            }

            return new WorkflowUserInfo
            {
                ID = user.ID,
                Name = user.Name,
                // AppBox 的显示名是中文名，为空时退回登录账号
                DisplayName = String.IsNullOrEmpty(user.ChineseName) ? user.Name : user.ChineseName,
                Enabled = user.Enabled,
                DeptID = user.DeptID,
                DeptName = user.Dept == null ? String.Empty : user.Dept.Name,
                RoleNames = user.Roles == null ? new List<string>() : user.Roles.Select(r => r.Name).ToList()
            };
        }
    }
}
