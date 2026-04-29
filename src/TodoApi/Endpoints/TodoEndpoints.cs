using TodoApi.Models;
using TodoApi.Services;
using TodoApi.Validators;

namespace TodoApi.Endpoints;

/// <summary>
/// Todo API 端点定义
///
/// 【最佳实践】Minimal API 端点组织方式：
/// 1. 使用静态类 + 扩展方法，将相关路由集中管理
/// 2. 使用 MapGroup 建立路由前缀分组
/// 3. 使用 TypedResults 替代 Results —— 编译器能推断返回类型，
///    OpenAPI 自动生成更精确的文档
/// 4. 每个方法签名直接声明依赖参数（DI 自动解析）
/// 5. .NET 10 中 AddOpenApi() + MapOpenApi() 已自动为所有端点生成文档，
///    无需在每个端点上调用 WithOpenApi()（该方法已标记为 Obsolete）
/// </summary>
public static class TodoEndpoints
{
    public static RouteGroupBuilder MapTodoEndpoints(this WebApplication app)
    {
        // 【最佳实践】使用 MapGroup 统一路由前缀和标签
        var group = app.MapGroup("/api/todos")
            .WithTags("Todos");          // Swagger 分组标签

        group.MapGet("/", GetAll)
            .WithName("GetAllTodos")
            .WithSummary("获取所有 Todo，支持按完成状态筛选");

        group.MapGet("/{id:int}", GetById)
            .WithName("GetTodoById")
            .WithSummary("根据 ID 获取单个 Todo");

        group.MapPost("/", Create)
            .WithName("CreateTodo")
            .WithSummary("创建新的 Todo");

        group.MapPut("/{id:int}", Update)
            .WithName("UpdateTodo")
            .WithSummary("更新 Todo（支持部分更新）");

        group.MapDelete("/{id:int}", Delete)
            .WithName("DeleteTodo")
            .WithSummary("删除 Todo");

        return group;
    }

    /// <summary>
    /// 【最佳实践】TypedResults 返回强类型结果：
    /// - Ok<T> 对应 200
    /// - NotFound 对应 404
    /// - ValidationProblem 对应 400
    /// 编译器能自动推断 ProducesResponseType，Swagger 文档更准确
    /// </summary>
    private static async Task<IResult> GetAll(
        ITodoService todoService,
        bool? isCompleted = null)
    {
        var todos = await todoService.GetAllAsync(isCompleted);
        return TypedResults.Ok(todos);
    }

    private static async Task<IResult> GetById(
        int id,
        ITodoService todoService)
    {
        var todo = await todoService.GetByIdAsync(id);
        return todo is not null
            ? TypedResults.Ok(todo)
            : TypedResults.NotFound(new { message = $"Todo with id {id} not found." });
    }

    private static async Task<IResult> Create(
        CreateTodoRequest request,
        ITodoService todoService)
    {
        // 手动验证
        var (isValid, errors) = TodoValidator.ValidateCreate(request);
        if (!isValid)
        {
            // 【最佳实践】ValidationProblem 返回标准格式的验证错误
            return TypedResults.ValidationProblem(
                errors.ToDictionary(e => "validation", e => new[] { e }));
        }

        var todo = await todoService.CreateAsync(request);

        // 【最佳实践】CreatedAtRoute 返回 201 + Location Header
        // 客户端可通过 Location 获取新创建的资源
        return TypedResults.CreatedAtRoute(todo, "GetTodoById", new { id = todo.Id });
    }

    private static async Task<IResult> Update(
        int id,
        UpdateTodoRequest request,
        ITodoService todoService)
    {
        var (isValid, errors) = TodoValidator.ValidateUpdate(request);
        if (!isValid)
        {
            return TypedResults.ValidationProblem(
                errors.ToDictionary(e => "validation", e => new[] { e }));
        }

        var todo = await todoService.UpdateAsync(id, request);
        return todo is not null
            ? TypedResults.Ok(todo)
            : TypedResults.NotFound(new { message = $"Todo with id {id} not found." });
    }

    private static async Task<IResult> Delete(
        int id,
        ITodoService todoService)
    {
        var deleted = await todoService.DeleteAsync(id);
        return deleted
            ? TypedResults.NoContent()
            : TypedResults.NotFound(new { message = $"Todo with id {id} not found." });
    }
}
