using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Middleware;
using TodoApi.Services;

namespace TodoApi.Extensions;

/// <summary>
/// 服务注册扩展方法
///
/// 【最佳实践】使用扩展方法组织 DI 注册：
/// 1. 按功能领域分组注册（如 AddTodoServices、AddDatabase）
/// 2. 保持 Program.cs 简洁，一眼看清应用配置全貌
/// 3. 大项目可以按模块拆分多个扩展类
///
/// DI 生命周期速查：
/// - Singleton：应用生命周期只创建一次（配置、HttpClient 工厂等）
/// - Scoped：每个 HTTP 请求创建一次（DbContext、业务 Service）
/// - Transient：每次注入都创建新实例（轻量无状态工具类）
/// </summary>
public static class ServiceExtensions
{
    public static IServiceCollection AddTodoServices(this IServiceCollection services)
    {
        // 【最佳实践】Scoped 生命周期 —— 每个请求一个 Service 实例，
        // 与 DbContext 的 Scoped 生命周期保持一致
        services.AddScoped<ITodoService, TodoService>();

        return services;
    }

    public static IServiceCollection AddTodoDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 【最佳实践】从配置文件读取连接字符串，不硬编码
        var connectionString = configuration.GetConnectionString("TodoDb")
            ?? "Data Source=todo.db";

        services.AddDbContext<TodoDbContext>(options =>
            options.UseSqlite(connectionString));

        return services;
    }

    public static IServiceCollection AddTodoExceptionHandling(this IServiceCollection services)
    {
        // 注册全局异常处理器（.NET 8+ 推荐方式）
        services.AddExceptionHandler<GlobalExceptionHandler>();
        // ProblemDetails 服务，统一错误响应格式
        services.AddProblemDetails();

        return services;
    }

    public static IServiceCollection AddTodoHealthChecks(
        this IServiceCollection services)
    {
        // 【最佳实践】Health Check 用于 K8s/容器编排的存活和就绪探针
        services.AddHealthChecks()
            .AddDbContextCheck<TodoDbContext>(name: "database");

        return services;
    }
}
