using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Endpoints;
using TodoApi.Extensions;

// ==========================================
// .NET 10 Minimal API 项目入口
// ==========================================
//
// 【最佳实践】Program.cs 是应用的组装点：
// 1. 上半部分：注册服务（DI 容器配置）
// 2. 下半部分：配置中间件管道（请求处理流水线）
// 3. 保持 Program.cs 精简，具体逻辑通过扩展方法封装

var builder = WebApplication.CreateBuilder(args);

// ---- 服务注册 ----

// 全局异常处理 + ProblemDetails（RFC 7807 标准错误格式）
builder.Services.AddTodoExceptionHandling();

// 数据库（EF Core + SQLite）
builder.Services.AddTodoDatabase(builder.Configuration);

// 业务服务
builder.Services.AddTodoServices();

// 健康检查（用于容器编排 liveness/readiness 探针）
builder.Services.AddTodoHealthChecks();

// 【最佳实践】OpenAPI 文档生成
// .NET 10 内置了 OpenAPI 支持，无需再装 Swashbuckle
builder.Services.AddOpenApi();

var app = builder.Build();

// ---- 中间件管道 ----
// 【最佳实践】中间件顺序很重要，异常处理必须在最外层

// 全局异常处理中间件
app.UseExceptionHandler();

// 开发环境显示 OpenAPI 文档
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// 健康检查端点
// /health 返回整体状态（Healthy/Degraded/Unhealthy）
app.MapHealthChecks("/health");

// 注册 Todo API 端点
app.MapTodoEndpoints();

// ---- 自动迁移（仅开发环境） ----
// 【最佳实践】生产环境应使用 dotnet ef database update 或 CI/CD 管道执行迁移
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TodoDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.Run();

// 【最佳实践】暴露 Program 类供集成测试使用
// WebApplicationFactory<Program> 需要访问此类型
// partial 不改变运行时行为，仅让编译器允许外部引用
public partial class Program;
