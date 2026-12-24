using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// Grid 排序 + 数据库分页扩展，与 AppBox 项目中的实现保持一致。
    /// </summary>
    public static class QueryableExtensions
    {
        public static async Task<List<T>> SortAndPageAsync<T>(this IQueryable<T> q, Grid grid) where T : class
        {
            return await SortAndPageAsync<T>(q, grid.PageIndex, grid.PageSize, grid.RecordCount, grid.SortField, grid.SortDirection);
        }

        public static async Task<List<T>> SortAsync<T>(this IQueryable<T> q, Grid grid) where T : class
        {
            return await SortAsync<T>(q, grid.SortField, grid.SortDirection);
        }

        private static async Task<List<T>> SortAsync<T>(IQueryable<T> q, string sortField, string sortDirection)
        {
            return await q.SortBy(sortField + " " + sortDirection).ToListAsync();
        }

        private static async Task<List<T>> SortAndPageAsync<T>(IQueryable<T> q, int pageIndex, int pageSize, int recordCount, string sortField, string sortDirection)
        {
            int pageCount = recordCount / pageSize;
            if (recordCount % pageSize != 0)
            {
                pageCount++;
            }
            if (pageIndex > pageCount - 1)
            {
                pageIndex = pageCount - 1;
            }
            if (pageIndex < 0)
            {
                pageIndex = 0;
            }

            return await q.SortBy(sortField + " " + sortDirection)
                .Skip(pageIndex * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }
    }
}
