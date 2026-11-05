namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record DashboardTaskStatusDto(
    string Status,
    int Count
);