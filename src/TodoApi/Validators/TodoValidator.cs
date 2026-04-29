using TodoApi.Models;

namespace TodoApi.Validators;

/// <summary>
/// 手动验证器
///
/// 【最佳实践】验证方式的选择：
/// 1. 小项目：手动验证（如本文件），零依赖，逻辑清晰
/// 2. 中大项目：推荐 FluentValidation（NuGet 包），声明式规则更易维护
/// 3. .NET 10 还支持 Minimal API 的 [Validate] 特性（实验性）
///
/// 这里使用 Result Pattern 返回验证结果，而非直接抛异常：
/// - 异常用于意料之外的错误（Exception = Exceptional）
/// - 验证失败是业务预期内的情况，用返回值表达更合理
/// </summary>
public static class TodoValidator
{
    public static (bool IsValid, string[] Errors) ValidateCreate(CreateTodoRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.Title))
            errors.Add("Title is required.");

        if (request.Title?.Length > 200)
            errors.Add("Title must be 200 characters or less.");

        if (request.Description?.Length > 1000)
            errors.Add("Description must be 1000 characters or less.");

        return (errors.Count == 0, errors.ToArray());
    }

    public static (bool IsValid, string[] Errors) ValidateUpdate(UpdateTodoRequest request)
    {
        var errors = new List<string>();

        if (request.Title is not null && string.IsNullOrWhiteSpace(request.Title))
            errors.Add("Title cannot be empty when provided.");

        if (request.Title?.Length > 200)
            errors.Add("Title must be 200 characters or less.");

        if (request.Description?.Length > 1000)
            errors.Add("Description must be 1000 characters or less.");

        return (errors.Count == 0, errors.ToArray());
    }
}
