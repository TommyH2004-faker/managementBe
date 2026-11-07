
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

/// <summary>
/// Cung cấp danh sách Entity và Field mà AI được phép truy vấn.
/// </summary>
public interface IAISchemaProvider
{
    AIQuerySchema GetSchema();
}
