using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TodoApi.Models;

namespace TodoApi.Data;

/// <summary>
/// EF Core DbContext
///
/// 【最佳实践】
/// 1. 继承 DbContext，通过构造函数注入 DbContextOptions（DI 友好）
/// 2. 在 OnModelCreating 中使用 Fluent API 配置实体映射（比 Data Annotation 更灵活）
/// 3. 分离配置到 IEntityTypeConfiguration<T>（大项目推荐），小项目直接写在 OnModelCreating 即可
/// </summary>
public class TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)
{
    /// <summary>
    /// DbSet 代表数据库中的一张表，EF Core 会自动创建名为 "Todos" 的表
    /// </summary>
    public DbSet<TodoItem> Todos => Set<TodoItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 【最佳实践】使用 Fluent API 精确控制数据库 Schema
        modelBuilder.Entity<TodoItem>(entity =>
        {
            // 限制字段长度，避免 nvarchar(max)
            entity.Property(t => t.Title).HasMaxLength(200).IsRequired();
            entity.Property(t => t.Description).HasMaxLength(1000);

            // 添加索引提升查询性能
            entity.HasIndex(t => t.IsCompleted);
            entity.HasIndex(t => t.CreatedAt);
        });

        // 【最佳实践】SQLite 不原生支持 DateTimeOffset 排序和比较
        // 需要为所有 DateTimeOffset 属性添加值转换器，将其存储为 long（Ticks）
        // 这是 EF Core + SQLite 的经典坑，生产环境用 PostgreSQL/SQL Server 则不需要
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTimeOffset))
                    {
                        property.SetValueConverter(
                            new DateTimeOffsetToBinaryConverter());
                    }
                    else if (property.ClrType == typeof(DateTimeOffset?))
                    {
                        property.SetValueConverter(
                            new DateTimeOffsetToBinaryConverter());
                    }
                }
            }
        }
    }
}
