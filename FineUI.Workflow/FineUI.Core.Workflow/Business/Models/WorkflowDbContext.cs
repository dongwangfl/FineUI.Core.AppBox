using System;
using Microsoft.EntityFrameworkCore;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 工作流模块独立的数据库上下文（Code First）。与 AppBox 主库互不影响。
    /// </summary>
    public class WorkflowDbContext : DbContext
    {
        public WorkflowDbContext(DbContextOptions<WorkflowDbContext> options) : base(options)
        {
        }

        public DbSet<WorkflowDefinition> Definitions { get; set; }
        public DbSet<WorkflowStep> Steps { get; set; }

        public DbSet<WorkflowInstance> Instances { get; set; }
        public DbSet<WorkflowInstanceStep> InstanceSteps { get; set; }
        public DbSet<WorkflowTask> Tasks { get; set; }
        public DbSet<WorkflowHistory> Histories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // MariaDB 下统一使用 utf8mb4 及不区分大小写的排序规则，行为与 SQL Server 默认排序规则一致
            if (Database.IsMySql())
            {
                modelBuilder.UseCollation("utf8mb4_general_ci");
            }

            // 流程定义与步骤：一对多，删除定义时级联删除步骤
            modelBuilder.Entity<WorkflowDefinition>()
                .HasIndex(d => d.Code)
                .IsUnique();

            modelBuilder.Entity<WorkflowDefinition>()
                .HasMany(d => d.Steps)
                .WithOne(s => s.Definition)
                .HasForeignKey(s => s.DefinitionID)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            // 实例与步骤快照/任务/历史：删除实例时级联删除
            modelBuilder.Entity<WorkflowInstance>()
                .HasMany(i => i.Steps)
                .WithOne()
                .HasForeignKey(s => s.InstanceID)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<WorkflowInstance>()
                .HasMany(i => i.Histories)
                .WithOne()
                .HasForeignKey(h => h.InstanceID)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<WorkflowInstance>()
                .HasMany(i => i.Tasks)
                .WithOne(t => t.Instance)
                .HasForeignKey(t => t.InstanceID)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            // 常用查询索引
            modelBuilder.Entity<WorkflowTask>()
                .HasIndex(t => new { t.ApproverID, t.Status });

            modelBuilder.Entity<WorkflowInstance>()
                .HasIndex(i => new { i.CreatorID, i.Status });
        }
    }
}
