using System;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FineUI.Core.Workflow
{
    /// <summary>
    /// 工作流模块的可配置项（appsettings.json 的 Workflow 节）。
    /// </summary>
    public class WorkflowOptions
    {
        /// <summary>流程管理（新建/编辑/删除流程与步骤）允许的角色名称，默认「系统管理员」</summary>
        public string[] AdministratorRoleNames { get; set; }

        public static WorkflowOptions FromConfiguration(IConfiguration configuration)
        {
            WorkflowOptions options = new WorkflowOptions();

            string[] roleNames = configuration.GetSection("Workflow:AdministratorRoleNames").Get<string[]>();
            if (roleNames == null || roleNames.Length == 0)
            {
                roleNames = new string[] { "系统管理员" };
            }
            options.AdministratorRoleNames = roleNames;

            return options;
        }
    }

    /// <summary>
    /// 工作流模块的注册入口。宿主项目只需要：
    /// 1. services.AddWorkflowModule(Configuration)；
    /// 2. 自行注册 IWorkflowUserDirectory（把宿主的用户/角色转换成 WorkflowUserInfo）；
    /// 3. 启动时调用 WorkflowDbInitializer.Initialize(context) 初始化工作流库。
    ///
    /// 工作流使用独立的数据库，连接字符串名称来自 Workflow:ConnectionName；
    /// 名称中包含 "MariaDB" 时使用 Pomelo（MariaDB），否则使用 SqlServer 提供程序。
    /// </summary>
    public static class WorkflowModule
    {
        public const string DefaultConnectionName = "MariaDBWorkflow";

        public static IServiceCollection AddWorkflowModule(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton(WorkflowOptions.FromConfiguration(configuration));

            services.AddDbContext<WorkflowDbContext>(options => ConfigureDbContext(options, configuration));

            // 审批人解析、流程引擎、流程定义维护
            services.AddScoped<IWorkflowApproverResolver, DefaultWorkflowApproverResolver>();
            services.AddScoped<IWorkflowEventListener, WorkflowEventListener>();
            services.AddScoped<IWorkflowEngine, WorkflowEngine>();
            services.AddScoped<WorkflowDefinitionService>();

            return services;
        }

        /// <summary>按 Workflow:ConnectionName 指定的连接字符串创建数据库上下文</summary>
        public static void ConfigureDbContext(DbContextOptionsBuilder options, IConfiguration configuration)
        {
            string connectionName = configuration["Workflow:ConnectionName"];
            if (String.IsNullOrWhiteSpace(connectionName))
            {
                connectionName = DefaultConnectionName;
            }

            string connectionString = configuration.GetConnectionString(connectionName);
            if (String.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(String.Format(
                    "没有找到工作流数据库连接字符串 ConnectionStrings:{0}，请检查 appsettings.json。", connectionName));
            }

            if (connectionName.IndexOf("MariaDB", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                options.UseMySql(connectionString, new MariaDbServerVersion(new Version(10, 11, 19)));
            }
            else
            {
                options.UseSqlServer(connectionString);
            }
        }
    }
}
