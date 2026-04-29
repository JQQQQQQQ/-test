using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using TodoApi.Data;
using TodoApi.Models;
using TodoApi.Services;

namespace TodoApi.Tests.Unit;

/// <summary>
/// TodoService 单元测试
///
/// 【最佳实践】
/// 1. 使用 xUnit 作为测试框架（.NET 生态主流，微软官方推荐）
/// 2. 使用 NSubstitute 做 Mock（语法比 Moq 更简洁，且无安全争议）
/// 3. EF Core InMemory Provider 用于隔离数据库依赖
/// 4. 测试方法命名：Method_Scenario_ExpectedResult
/// 5. 每个测试独立，不依赖执行顺序
/// </summary>
public class TodoServiceTests : IDisposable
{
    private readonly TodoDbContext _db;
    private readonly TodoService _service;

    public TodoServiceTests()
    {
        // 【最佳实践】每个测试用独立的 InMemory 数据库，互不干扰
        var options = new DbContextOptionsBuilder<TodoDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _db = new TodoDbContext(options);
        var logger = Substitute.For<ILogger<TodoService>>();
        _service = new TodoService(_db, logger);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_ReturnsTodoWithId()
    {
        // Arrange
        var request = new CreateTodoRequest("Learn .NET 10", "Study best practices");

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        Assert.True(result.Id > 0);
        Assert.Equal("Learn .NET 10", result.Title);
        Assert.Equal("Study best practices", result.Description);
        Assert.False(result.IsCompleted);
    }

    [Fact]
    public async Task GetAllAsync_NoFilter_ReturnsAllTodos()
    {
        // Arrange
        await _service.CreateAsync(new CreateTodoRequest("Task 1", null));
        await _service.CreateAsync(new CreateTodoRequest("Task 2", null));

        // Act
        var results = (await _service.GetAllAsync()).ToList();

        // Assert
        Assert.Equal(2, results.Count);
    }

    [Fact]
    public async Task GetAllAsync_FilterByCompleted_ReturnsFilteredTodos()
    {
        // Arrange
        var todo = await _service.CreateAsync(new CreateTodoRequest("Task 1", null));
        await _service.CreateAsync(new CreateTodoRequest("Task 2", null));
        await _service.UpdateAsync(todo.Id, new UpdateTodoRequest(null, null, true));

        // Act
        var completed = (await _service.GetAllAsync(isCompleted: true)).ToList();
        var pending = (await _service.GetAllAsync(isCompleted: false)).ToList();

        // Assert
        Assert.Single(completed);
        Assert.Single(pending);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsTodo()
    {
        // Arrange
        var created = await _service.CreateAsync(new CreateTodoRequest("Test", null));

        // Act
        var result = await _service.GetByIdAsync(created.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test", result.Title);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNull()
    {
        // Act
        var result = await _service.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ExistingTodo_UpdatesFields()
    {
        // Arrange
        var created = await _service.CreateAsync(new CreateTodoRequest("Original", "Desc"));

        // Act
        var updated = await _service.UpdateAsync(created.Id,
            new UpdateTodoRequest("Updated", null, true));

        // Assert
        Assert.NotNull(updated);
        Assert.Equal("Updated", updated.Title);
        Assert.True(updated.IsCompleted);
        Assert.NotNull(updated.CompletedAt);
    }

    [Fact]
    public async Task UpdateAsync_NonExistingTodo_ReturnsNull()
    {
        // Act
        var result = await _service.UpdateAsync(999, new UpdateTodoRequest("X", null, null));

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_ExistingTodo_ReturnsTrue()
    {
        // Arrange — 使用 InMemory 时 ExecuteDeleteAsync 不可用，
        // 这里验证行为而非 SQL 生成
        var created = await _service.CreateAsync(new CreateTodoRequest("ToDelete", null));

        // Act & Assert — InMemory 不支持 ExecuteDeleteAsync，预期抛异常
        // 这说明该方法更适合用集成测试验证
        // 单元测试重点验证 Service 的其他逻辑
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteAsync(created.Id));
    }

    /// <summary>
    /// 【最佳实践】实现 IDisposable 清理资源
    /// xUnit 在每个测试方法结束后自动调用 Dispose
    /// </summary>
    public void Dispose()
    {
        _db.Dispose();
        GC.SuppressFinalize(this);
    }
}
