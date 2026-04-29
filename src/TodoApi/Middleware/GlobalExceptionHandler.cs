using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace TodoApi.Middleware;

/// <summary>
/// 全局异常处理器
///
/// 【最佳实践】.NET 8+ 推荐使用 IExceptionHandler 接口：
/// 1. 替代旧的 UseExceptionHandler + lambda 写法
/// 2. 支持 DI 注入，可以使用 ILogger 等服务
/// 3. 返回标准的 Problem Details（RFC 7807），前端可统一解析错误格式
/// 4. 多个 Handler 可以链式处理，返回 false 表示交给下一个处理
///
/// Problem Details 标准格式：
/// {
///   "type": "https://tools.ietf.org/html/rfc7807",
///   "title": "Internal Server Error",
///   "status": 500,
///   "detail": "An unexpected error occurred.",
///   "traceId": "00-abc123..."
/// }
/// </summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // 【最佳实践】记录完整异常信息，包含堆栈
        logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Internal Server Error",
            Detail = httpContext.RequestServices.GetService<IWebHostEnvironment>()?.IsDevelopment() == true
                ? $"{exception.GetType().Name}: {exception.Message}"
                : "An unexpected error occurred. Please try again later.",
            // 自动附加 TraceId，方便排查问题
            Extensions = { ["traceId"] = httpContext.TraceIdentifier }
        };

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        // 返回 true 表示异常已处理完毕
        return true;
    }
}
