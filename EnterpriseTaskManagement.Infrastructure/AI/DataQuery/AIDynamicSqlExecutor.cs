
using System.Data;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery;

/// <summary>
/// Thực thi truy vấn SQL được sinh từ AIDynamicSqlGenerator.
/// Chỉ sử dụng DbCommand và parameter.
/// </summary>
public sealed class AIDynamicSqlExecutor
{
    private const int CommandTimeoutSeconds = 15;
    private const int MaxRows = 100;

    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<AIDynamicSqlExecutor> _logger;

    public AIDynamicSqlExecutor(
        ApplicationDbContext dbContext,
        ILogger<AIDynamicSqlExecutor> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Dictionary<string, object?>>> ExecuteAsync(
        GeneratedAIQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (string.IsNullOrWhiteSpace(query.Sql))
            throw new InvalidOperationException("SQL không được để trống.");

        var connection = _dbContext.Database.GetDbConnection();

        var shouldCloseConnection =
            connection.State != ConnectionState.Open;

        try
        {
            if (shouldCloseConnection)
            {
                await connection.OpenAsync(cancellationToken);
            }

            await using var command = connection.CreateCommand();

            command.CommandType = CommandType.Text;
            command.CommandTimeout = CommandTimeoutSeconds;
            command.CommandText = query.Sql;

            // Parameter hóa toàn bộ giá trị.
            foreach (var item in query.Parameters)
            {
                var parameter = command.CreateParameter();

                parameter.ParameterName = item.Key;
                parameter.Value = item.Value ?? DBNull.Value;

                command.Parameters.Add(parameter);
            }

            var results = new List<Dictionary<string, object?>>();

            await using var reader = await command.ExecuteReaderAsync(
                CommandBehavior.SequentialAccess,
                cancellationToken);

            while (results.Count < MaxRows &&
                   await reader.ReadAsync(cancellationToken))
            {
                var row = new Dictionary<string, object?>(
                    StringComparer.OrdinalIgnoreCase);

                for (var i = 0; i < reader.FieldCount; i++)
                {
                    var columnName = reader.GetName(i);

                    row[columnName] = await reader.IsDBNullAsync(
                        i,
                        cancellationToken)
                        ? null
                        : reader.GetValue(i);
                }

                results.Add(row);
            }

            return results;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Dynamic SQL execution failed.");

            throw new InvalidOperationException(
                "Không thể truy vấn dữ liệu doanh nghiệp.",
                ex);
        }
        finally
        {
            if (shouldCloseConnection &&
                connection.State == ConnectionState.Open)
            {
                await connection.CloseAsync();
            }
        }
    }
}
