using System.Collections.Generic;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 审批人相关的用户信息（与具体用户表解耦，宿主项目只要转换出自己的用户即可）。
    /// </summary>
    public class WorkflowUserInfo
    {
        public int ID { get; set; }

        public string Name { get; set; }

        public string DisplayName { get; set; }

        public bool Enabled { get; set; }

        /// <summary>所属部门（按部门条件筛选审批人时使用）</summary>
        public int? DeptID { get; set; }

        public string DeptName { get; set; }

        public List<string> RoleNames { get; set; }

        public WorkflowUserInfo()
        {
            RoleNames = new List<string>();
        }

        public string DisplayText
        {
            get
            {
                return string.IsNullOrEmpty(DisplayName) ? Name : string.Format("{0}（{1}）", DisplayName, Name);
            }
        }
    }

    /// <summary>
    /// 角色信息。步骤按角色确定审批人时使用角色名称匹配。
    /// </summary>
    public class WorkflowRoleInfo
    {
        public int ID { get; set; }

        public string Name { get; set; }
    }

    /// <summary>
    /// 部门信息。步骤的「按部门条件」可以指定其中某个部门。
    /// </summary>
    public class WorkflowDeptInfo
    {
        public int ID { get; set; }

        public string Name { get; set; }
    }
}
