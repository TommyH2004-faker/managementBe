using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Infrastructure.Persistence;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery.Tools;

/// <summary>
/// Giao diện cho từng công cụ nghiệp vụ SQL của Chatbot AI.
/// </summary>
public interface ITool
{
    /// <summary>Tên tool duy nhất được router nhận diện.</summary>
    string Name { get; }

    /// <summary>Mô tả ngắn gọn về chức năng của công cụ.</summary>
    string Description { get; }

    /// <summary>Thực thi câu truy vấn có áp dụng phân quyền nghiêm ngặt.</summary>
    Task<object?> ExecuteAsync(
        Dictionary<string, string> parameters,
        AIQueryContext context,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default);
}

