using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models;

namespace TodoApi.Services;

/// <summary>
/// Todo 服务实现
///
/// 【最佳实践】
/// 1. 通过构造函数注入依赖（Primary Constructor，C# 12+）
/// 2. 业务逻辑集中在 Service 层，Endpoint 只负责 HTTP 协议映射
/// 3. 使用 ILogger<T> 进行结构化日志记录
/// 4. 所有数据库操作使用 async/await，不阻塞线程
/// </summary>
public class TodoService(TodoDbContext db, ILogger<TodoService> logger) : ITodoService
{
    public async Task<IEnumerable<TodoItem>> GetAllAsync(bool? isCompleted = null)
    {
        // 【最佳实践】使用 IQueryable 延迟查询，按需组合条件
        var query = db.Todos.AsQueryable();

        if (isCompleted.HasValue)
        {
            query = query.Where(t => t.IsCompleted == isCompleted.Value);
        }

        // AsNoTracking() 用于只读查询，跳过变更追踪，提升性能
        return await query
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<TodoItem?> GetByIdAsync(int id)
    {
        return await db.Todos.FindAsync(id);
    }

    public async Task<TodoItem> CreateAsync(CreateTodoRequest request)
    {
        var todo = new TodoItem
        {
            Title = request.Title,
            Description = request.Description
        };

        db.Todos.Add(todo);
        await db.SaveChangesAsync();

        // 【最佳实践】结构化日志 —— 使用模板语法而非字符串插值
        // 这样日志聚合工具（如 Seq、ELK）能正确解析字段
        logger.LogInformation("Todo created: {TodoId} - {Title}", todo.Id, todo.Title);

        return todo;
    }

    public async Task<TodoItem?> UpdateAsync(int id, UpdateTodoRequest request)
    {
        var todo = await db.Todos.FindAsync(id);
        if (todo is null) return null;

        // 【最佳实践】仅更新传入的字段（Patch 语义）
        if (request.Title is not null)
            todo.Title = request.Title;

        if (request.Description is not null)
            todo.Description = request.Description;

        if (request.IsCompleted.HasValue)
        {
            todo.IsCompleted = request.IsCompleted.Value;
            todo.CompletedAt = request.IsCompleted.Value ? DateTimeOffset.UtcNow : null;
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Todo updated: {TodoId}", todo.Id);

        return todo;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        // 【最佳实践】ExecuteDeleteAsync（EF Core 7+）直接生成 DELETE SQL，
        // 无需先加载实体到内存，性能更好
        var rows = await db.Todos.Where(t => t.Id == id).ExecuteDeleteAsync();
        if (rows > 0)
        {
            logger.LogInformation("Todo deleted: {TodoId}", id);
        }
        return rows > 0;
    }
}
