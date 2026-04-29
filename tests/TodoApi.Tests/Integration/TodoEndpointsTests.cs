using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Hosting;
using TodoApi.Data;
using TodoApi.Models;

namespace TodoApi.Tests.Integration;

/// <summary>
/// 自定义 WebApplicationFactory
///
/// 【最佳实践】
/// 1. 继承 WebApplicationFactory&lt;Program&gt; 集中配置测试环境
/// 2. 使用 SQLite in-memory 替代真实数据库（行为比 EF InMemory Provider 更贴近生产）
/// 3. 通过 ConfigureWebHost 替换服务注册
/// </summary>
public class TodoApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    public TodoApiFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // 彻底移除所有 TodoDbContext 相关服务
            var toRemove = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<TodoDbContext>) ||
                    d.ServiceType == typeof(TodoDbContext) ||
                    (d.ServiceType.IsGenericType &&
                     d.ServiceType.GenericTypeArguments.Any(t => t == typeof(TodoDbContext))))
                .ToList();
            foreach (var d in toRemove) services.Remove(d);

            // 使用共享的 SQLite in-memory 连接
            services.AddDbContext<TodoDbContext>(options =>
                options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        _connection.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>
/// 集成测试 —— 测试完整的 HTTP 请求/响应流程
///
/// 【最佳实践】
/// 1. IClassFixture 让所有测试方法共享同一个应用实例（启动一次，运行所有测试）
/// 2. 测试 HTTP 状态码、响应体、Header 等完整行为
/// 3. 测试之间共享数据库——反映真实使用场景
/// </summary>
public class TodoEndpointsTests : IClassFixture<TodoApiFactory>
{
    private readonly HttpClient _client;

    public TodoEndpointsTests(TodoApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_ReturnsSuccessStatusCode()
    {
        // Act
        var response = await _client.GetAsync("/api/todos");

        // Assert — 读取响应体以便调试
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode,
            $"Expected success but got {response.StatusCode}: {body}");
        var todos = await response.Content.ReadFromJsonAsync<TodoItem[]>();
        Assert.NotNull(todos);
    }

    [Fact]
    public async Task Create_ValidRequest_Returns201WithLocation()
    {
        // Arrange
        var request = new CreateTodoRequest("Integration test todo", "Testing the full pipeline");

        // Act
        var response = await _client.PostAsJsonAsync("/api/todos", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        // 【最佳实践】验证 Location Header 存在，符合 REST 规范
        Assert.NotNull(response.Headers.Location);

        var created = await response.Content.ReadFromJsonAsync<TodoItem>();
        Assert.NotNull(created);
        Assert.Equal("Integration test todo", created.Title);
    }

    [Fact]
    public async Task Create_EmptyTitle_Returns400ValidationError()
    {
        // Arrange
        var request = new CreateTodoRequest("", null);

        // Act
        var response = await _client.PostAsJsonAsync("/api/todos", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_NonExisting_Returns404()
    {
        // Act
        var response = await _client.GetAsync("/api/todos/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task HealthCheck_ReturnsHealthy()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", body);
    }

    [Fact]
    public async Task FullCrudWorkflow_Success()
    {
        // 【最佳实践】端到端测试验证完整的 CRUD 流程

        // 1. Create
        var createResponse = await _client.PostAsJsonAsync("/api/todos",
            new CreateTodoRequest("Workflow test", "Full CRUD"));
        createResponse.EnsureSuccessStatusCode();
        var created = await createResponse.Content.ReadFromJsonAsync<TodoItem>();
        Assert.NotNull(created);

        // 2. Read
        var getResponse = await _client.GetAsync($"/api/todos/{created.Id}");
        getResponse.EnsureSuccessStatusCode();

        // 3. Update
        var updateResponse = await _client.PutAsJsonAsync($"/api/todos/{created.Id}",
            new UpdateTodoRequest("Updated workflow", null, true));
        updateResponse.EnsureSuccessStatusCode();
        var updated = await updateResponse.Content.ReadFromJsonAsync<TodoItem>();
        Assert.NotNull(updated);
        Assert.Equal("Updated workflow", updated.Title);
        Assert.True(updated.IsCompleted);

        // 4. Delete
        var deleteResponse = await _client.DeleteAsync($"/api/todos/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // 5. Verify deleted
        var verifyResponse = await _client.GetAsync($"/api/todos/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, verifyResponse.StatusCode);
    }
}
