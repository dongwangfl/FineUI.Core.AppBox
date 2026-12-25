using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using FineUI.Core;
using FineUI.Core.Workflow;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FineUI.Core.AppBox
{
    public class Startup
    {
        public IConfiguration Configuration { get; }
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        // 运行时调用此方法；在这里把服务注册进容器。
        // 如何配置应用的更多说明见 https://go.microsoft.com/fwlink/?LinkID=398940
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDistributedMemoryCache();
            services.AddSession();

            services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
            {
                options.LoginPath = new PathString("/Login");
                options.Cookie.HttpOnly = true;
            });

            // 配置请求参数限制
            services.Configure<FormOptions>(x =>
            {
                x.ValueCountLimit = 1024;   // 请求参数的个数限制（默认值：1024）
                x.ValueLengthLimit = 4194304;   // 单个请求参数值的长度限制（默认值：4194304 = 1024 * 1024 * 4）
            });

            // FineUI 服务
            services.AddFineUI(Configuration);

            // AddFineUI 已自动登记 FineUI 专属模型绑定器，以及启用 RazorForms 时所需的过滤器。
            services.AddRazorPages().AddNewtonsoftJson().AddRazorRuntimeCompilation();


            // 数据库连接字符串名称（在 appsettings.json 的 ConnectionStrings 节中定义）：
            // "SQLServer" 使用 SQL Server，"MariaDB" 使用 MariaDB 10.11.19。
            // 也可以通过配置/环境变量 ConnectionStringName 覆盖，切换数据库时无需改代码。
            string connectionStringName = Configuration["AppBox:ConnectionName"];
            if (string.IsNullOrWhiteSpace(connectionStringName))
            {
                connectionStringName = "MariaDB";
            }
            string connectionString = Configuration.GetConnectionString(connectionStringName);

            services.AddDbContext<AppBoxContext>(options =>
            {
                if (connectionStringName == "MariaDB")
                {
                    options.UseMySql(connectionString, new MariaDbServerVersion(new Version(10, 11, 19)));
                }
                else
                {
                    options.UseSqlServer(connectionString);
                }
            });

            // 工作流审批模块：独立数据库（Workflow:ConnectionName），独立服务；
            // 用户、角色由 AppBox 的用户目录适配器提供，模块内不保存用户数据。
            services.AddWorkflowModule(Configuration);
            services.AddScoped<IWorkflowUserDirectory, AppBoxWorkflowUserDirectory>();
        }

        // 运行时调用此方法；在这里配置 HTTP 请求管道。
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
            }

            app.UseStaticFiles();
            app.UseSession();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            // FineUI 中间件（确保 UseFineUI 位于 UseEndpoints 的前面）
            app.UseFineUI();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapRazorPages();
            });
        }
    }
}
