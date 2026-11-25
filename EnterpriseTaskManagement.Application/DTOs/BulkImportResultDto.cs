namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record BulkImportErrorDto(
    int RowNumber,
    string Identifier,
    string ErrorMessage,
    string? ErrorCode = null);

public sealed record BulkImportResultDto(
    int TotalRows,
    int SuccessCount,
    int FailedCount,
    IReadOnlyList<BulkImportErrorDto> Errors,
    IReadOnlyList<string>? Warnings = null
);
