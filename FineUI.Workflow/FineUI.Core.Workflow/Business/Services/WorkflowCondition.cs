using System;
using System.Collections.Generic;
using System.Globalization;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 步骤条件判断：
    /// 1) 进入条件：比较两个流程参数（数值优先，其次按字符串比较）决定本步骤是否需要审批；
    /// 2) 部门条件：把「指定部门」与「发起人所在部门」按与/或/非组合，筛选出符合的审批人。
    /// </summary>
    public static class WorkflowCondition
    {
        #region 进入条件

        /// <summary>
        /// 判断步骤的进入条件是否满足。
        /// parameterCount = 0 表示无条件；1 表示只判断参数1（与 0 比较）；2 表示比较参数1 与参数2。
        /// </summary>
        public static bool IsStepApplicable(int parameterCount, WorkflowConditionOperator conditionOperator,
            string parameter1Value, string parameter2Value)
        {
            if (parameterCount <= 0 || conditionOperator == WorkflowConditionOperator.None)
            {
                return true;
            }

            string left = parameter1Value ?? String.Empty;
            string right = parameterCount >= 2 ? (parameter2Value ?? String.Empty) : "0";

            return Compare(left, right, conditionOperator);
        }

        /// <summary>
        /// 比较两个文本值。两侧都能解析为数值时按数值比较，否则按字符串比较（忽略大小写）。
        /// </summary>
        public static bool Compare(string left, string right, WorkflowConditionOperator conditionOperator)
        {
            if (conditionOperator == WorkflowConditionOperator.None)
            {
                return true;
            }

            left = (left ?? String.Empty).Trim();
            right = (right ?? String.Empty).Trim();

            decimal leftNumber = 0;
            decimal rightNumber = 0;
            bool leftIsNumber = decimal.TryParse(left, NumberStyles.Number, CultureInfo.InvariantCulture, out leftNumber);
            bool rightIsNumber = decimal.TryParse(right, NumberStyles.Number, CultureInfo.InvariantCulture, out rightNumber);
            bool isNumber = leftIsNumber && rightIsNumber;

            int compare;
            if (isNumber)
            {
                compare = leftNumber.CompareTo(rightNumber);
            }
            else
            {
                compare = String.Compare(left, right, StringComparison.OrdinalIgnoreCase);
            }

            switch (conditionOperator)
            {
                case WorkflowConditionOperator.GreaterThan: return compare > 0;
                case WorkflowConditionOperator.GreaterOrEqual: return compare >= 0;
                case WorkflowConditionOperator.Equal: return compare == 0;
                case WorkflowConditionOperator.LessOrEqual: return compare <= 0;
                case WorkflowConditionOperator.LessThan: return compare < 0;
                case WorkflowConditionOperator.NotEqual: return compare != 0;
                default: return true;
            }
        }

        #endregion

        #region 部门条件

        /// <summary>
        /// 判断审批人是否满足步骤的部门条件。
        /// 与：审批人部门 = 指定部门 且 = 发起人部门；
        /// 或：审批人部门 = 指定部门 或 = 发起人部门；
        /// 非：审批人部门 ≠ 指定部门 且 ≠ 发起人部门。
        /// 未指定部门时只与发起人所在部门比较。
        /// </summary>
        public static bool IsDepartmentMatched(WorkflowDeptConditionType conditionType, int? conditionDeptID,
            WorkflowUserInfo approver, int? creatorDeptID)
        {
            if (conditionType == WorkflowDeptConditionType.None || approver == null)
            {
                return true;
            }

            bool matchConditionDept = conditionDeptID.HasValue && approver.DeptID == conditionDeptID.Value;
            bool matchCreatorDept = creatorDeptID.HasValue && approver.DeptID == creatorDeptID.Value;

            switch (conditionType)
            {
                case WorkflowDeptConditionType.And:
                    return conditionDeptID.HasValue ? (matchConditionDept && matchCreatorDept) : matchCreatorDept;
                case WorkflowDeptConditionType.Or:
                    return matchConditionDept || matchCreatorDept;
                case WorkflowDeptConditionType.Not:
                    return !matchConditionDept && !matchCreatorDept;
                default:
                    return true;
            }
        }

        /// <summary>按部门条件筛选审批人</summary>
        public static List<WorkflowUserInfo> FilterApprovers(WorkflowDeptConditionType conditionType, int? conditionDeptID,
            IEnumerable<WorkflowUserInfo> approvers, int? creatorDeptID)
        {
            List<WorkflowUserInfo> result = new List<WorkflowUserInfo>();
            if (approvers == null)
            {
                return result;
            }

            foreach (WorkflowUserInfo approver in approvers)
            {
                if (IsDepartmentMatched(conditionType, conditionDeptID, approver, creatorDeptID))
                {
                    result.Add(approver);
                }
            }

            return result;
        }

        #endregion
    }
}
