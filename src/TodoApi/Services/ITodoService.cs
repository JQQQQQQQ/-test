using TodoApi.Models;

namespace TodoApi.Services;

/// <summary>
/// Todo 服务接口
///
/// 【最佳实践】面向接口编程：
/// 1. Endpoint 层依赖接口而非实现，便于替换和测试
/// 2. 接口放在 Services 目录下，和实现类同目录（小项目足够）
/// 3. 大项目可抽到独立的 Contracts/Abstractions 项目中
/// </summary>
public interface ITodoService
{
    Task<IEnumerable<TodoItem>> GetAllAsync(bool? isCompleted = null);
    Task<TodoItem?> GetByIdAsync(int id);
    Task<TodoItem> CreateAsync(CreateTodoRequest request);
    Task<TodoItem?> UpdateAsync(int id, UpdateTodoRequest request);
    Task<bool> DeleteAsync(int id);
}
