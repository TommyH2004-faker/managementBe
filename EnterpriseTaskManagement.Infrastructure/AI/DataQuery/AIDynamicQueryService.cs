
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Features.AIChat.Services;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery;

/// <summary>
/// Điều phối quá trình thực thi truy vấn dữ liệu động:
/// 1. Kiểm tra Query Plan.
/// 2. Kiểm tra Data Scope.
/// 3. Sinh SQL an toàn.
/// 4. Thực thi SQL.
/// 5. Trả kết quả về Application.
/// </summary>
public sealed class AIDynamicQueryService : IAIDynamicQueryService
{
    private readonly AIQueryPlanValidator _validator;
    private readonly AIDynamicSqlGenerator _sqlGenerator;
    private readonly AIDynamicSqlExecutor _sqlExecutor;
    private readonly ILogger<AIDynamicQueryService> _logger;

    public AIDynamicQueryService(
        AIQueryPlanValidator validator,
        AIDynamicSqlGenerator sqlGenerator,
        AIDynamicSqlExecutor sqlExecutor,
        ILogger<AIDynamicQueryService> logger)
    {
        _validator = validator;
        _sqlGenerator = sqlGenerator;
        _sqlExecutor = sqlExecutor;
        _logger = logger;
    }

    public async Task<AIQueryExecutionResult> ExecuteAsync(
        AIQueryPlan plan,
        AIDataScope scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scope);

        // 1. Kiểm tra danh tính tài khoản.
        if (scope.UserId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Không xác định được tài khoản truy vấn dữ liệu.");
        }

        // 2. Chỉ thực thi SQL cho route sql hoặc hybrid.
        var route = plan.Route?.Trim();

        if (!string.Equals(route, "sql", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(route, "hybrid", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Không thể thực thi Dynamic SQL với route '{plan.Route}'.");
        }

        // 3. Validate Query Plan trước khi sinh SQL.
        var validation = _validator.Validate(plan);

        if (!validation.IsValid)
        {
            _logger.LogWarning(
                "AI Query Plan validation failed. UserId: {UserId}. Errors: {Errors}",
                scope.UserId,
                string.Join("; ", validation.Errors));

            throw new InvalidOperationException(
                "Query Plan không hợp lệ: " +
                string.Join("; ", validation.Errors));
        }

        cancellationToken.ThrowIfCancellationRequested();

        // 4. Sinh SQL.
        // SQL Generator phải tự thêm điều kiện Data Scope.
        var generatedQuery = _sqlGenerator.Generate(plan, scope);

        _logger.LogInformation(
            "Generated AI SQL query. UserId: {UserId}, Entity: {Entity}, Route: {Route}",
            scope.UserId,
            plan.Entity,
            route);

        cancellationToken.ThrowIfCancellationRequested();

        // 5. Thực thi SQL.
        var rows = await _sqlExecutor.ExecuteAsync(
            generatedQuery,
            cancellationToken);

        _logger.LogInformation(
            "AI Dynamic SQL executed. UserId: {UserId}, Entity: {Entity}, RowCount: {RowCount}",
            scope.UserId,
            plan.Entity,
            rows.Count);

        // 6. Trả kết quả.
        return new AIQueryExecutionResult(
            Entity: plan.Entity ?? string.Empty,
            Rows: rows,
            RowCount: rows.Count);
    }
}
