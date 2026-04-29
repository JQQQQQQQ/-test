namespace TodoApi.Models;

/// <summary>
/// Todo 领域模型
///
/// 【最佳实践】
/// 1. 使用 record 或 class 均可，这里用 class 因为它是可变实体
/// 2. 属性使用 required 关键字（C# 11+）强制构造时赋值
/// 3. 使用 DateTimeOffset 而非 DateTime，避免时区问题
/// </summary>
public class TodoItem
{
    public int Id { get; set; }

    /// <summary>
    /// required 修饰符确保创建时必须提供标题，编译器级别保障
    /// </summary>
    public required string Title { get; set; }

    public string? Description { get; set; }

    public bool IsCompleted { get; set; }

    /// <summary>
    /// 使用 DateTimeOffset 替代 DateTime —— 这是 .NET 现代项目的推荐做法，
    /// 它包含时区偏移量，在分布式系统和跨时区场景下更可靠
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAt { get; set; }
}

/// <summary>
/// 请求 DTO（Data Transfer Object）
///
/// 【最佳实践】使用 record 定义 DTO：
/// 1. 不可变，天然线程安全
/// 2. 自带值相等比较，方便测试断言
/// 3. 语法简洁，一行搞定
/// </summary>
public record CreateTodoRequest(string Title, string? Description);

public record UpdateTodoRequest(string? Title, string? Description, bool? IsCompleted);
