namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record SessionSummaryDto(
    int ActiveCount,
    int ExpiredCount,
    int RevokedCount);
