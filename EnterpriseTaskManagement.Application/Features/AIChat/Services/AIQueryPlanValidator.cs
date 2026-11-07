
using System.Globalization;
using System.Text.Json;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Services;

/// <summary>
/// Kiểm tra Query Plan trước khi cho phép chuyển sang Dynamic SQL.
/// Không thực thi SQL tại đây.
/// </summary>
public sealed class AIQueryPlanValidator
{
    private const int MaxLimit = 100;
    private const int MaxFilterCount = 20;
    private const int MaxMetricCount = 10;
    private const int MaxGroupByCount = 5;
    private const int MaxOrderByCount = 5;

    private static readonly HashSet<string> ValidRoutes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "sql",
            "vector",
            "hybrid",
            "clarify",
            "out_of_scope"
        };

    private static readonly HashSet<string> ValidMetricFunctions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "count",
            "sum",
            "avg",
            "min",
            "max"
        };

    private static readonly HashSet<string> ComparableOperators =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "greater_than",
            "less_than",
            "greater_than_or_equal",
            "less_than_or_equal"
        };

    private readonly IAISchemaProvider _schemaProvider;

    public AIQueryPlanValidator(IAISchemaProvider schemaProvider)
    {
        _schemaProvider = schemaProvider;
    }

    /// <summary>
    /// Kiểm tra toàn bộ Query Plan.
    /// </summary>
    public AIQueryPlanValidationResult Validate(AIQueryPlan? plan)
    {
        var errors = new List<string>();

        if (plan is null)
        {
            errors.Add("Query Plan không được để trống.");
            return Failure(errors);
        }

        // 1. Validate route
        var route = plan.Route?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(route) || !ValidRoutes.Contains(route))
        {
            errors.Add($"Route '{plan.Route}' không hợp lệ.");
            return Failure(errors);
        }

        // 2. Validate Limit
        if (plan.Limit < 1 || plan.Limit > MaxLimit)
        {
            errors.Add($"Limit phải nằm trong khoảng 1 đến {MaxLimit}.");
        }

        // Không cần SQL Schema cho các route này.
        if (route is "clarify" or "out_of_scope" or "vector")
        {
            return errors.Count == 0
                ? Success()
                : Failure(errors);
        }

        // 3. Load Schema
        var schema = _schemaProvider.GetSchema();

        if (schema?.Entities is null || schema.Entities.Count == 0)
        {
            errors.Add("Schema không có Entity hợp lệ.");
            return Failure(errors);
        }

        // 4. Validate Entity
        if (string.IsNullOrWhiteSpace(plan.Entity))
        {
            errors.Add("SQL Query Plan phải khai báo Entity.");
            return Failure(errors);
        }

        var entity = schema.Entities.FirstOrDefault(
            x => string.Equals(
                x.Name,
                plan.Entity.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (entity is null)
        {
            errors.Add($"Entity '{plan.Entity}' không nằm trong Schema.");
            return Failure(errors);
        }

        // 5. Validate Metrics
        var metrics = plan.Metrics ?? [];

        if (metrics.Count > MaxMetricCount)
        {
            errors.Add($"Số lượng Metrics không được vượt quá {MaxMetricCount}.");
        }

        var metricAliases = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var metric in metrics.Take(MaxMetricCount))
        {
            ValidateMetric(metric, entity, metricAliases, errors);
        }

        // 6. Validate Filters
        var filters = plan.Filters ?? [];

        if (filters.Count > MaxFilterCount)
        {
            errors.Add($"Số lượng Filters không được vượt quá {MaxFilterCount}.");
        }

        foreach (var filter in filters.Take(MaxFilterCount))
        {
            ValidateFilter(filter, entity, errors);
        }

        // 7. Validate GroupBy
        var groupBy = plan.GroupBy ?? [];

        if (groupBy.Count > MaxGroupByCount)
        {
            errors.Add($"GroupBy không được vượt quá {MaxGroupByCount} trường.");
        }

        foreach (var fieldName in groupBy.Take(MaxGroupByCount))
        {
            var field = FindField(entity, fieldName);

            if (field is null)
            {
                errors.Add($"GroupBy field '{fieldName}' không tồn tại.");
                continue;
            }

            if (field.IsSensitive)
            {
                errors.Add($"Không được nhóm theo trường nhạy cảm '{fieldName}'.");
                continue;
            }

            if (!field.IsGroupable)
            {
                errors.Add($"Trường '{fieldName}' không được phép GroupBy.");
            }
        }

        // 8. Validate OrderBy
        var orderBy = plan.OrderBy ?? [];

        if (orderBy.Count > MaxOrderByCount)
        {
            errors.Add($"OrderBy không được vượt quá {MaxOrderByCount} trường.");
        }

        foreach (var order in orderBy.Take(MaxOrderByCount))
        {
            if (order is null)
                continue;

            var direction = order.Direction?.Trim();

            if (!string.Equals(direction, "asc", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(direction, "desc", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"OrderBy direction '{order.Direction}' không hợp lệ.");
            }

            // Cho phép sắp xếp theo alias của Metric.
            if (metricAliases.Contains(order.Field))
                continue;

            var field = FindField(entity, order.Field);

            if (field is null)
            {
                errors.Add($"OrderBy field '{order.Field}' không tồn tại.");
                continue;
            }

            if (field.IsSensitive)
            {
                errors.Add($"Không được sắp xếp theo trường nhạy cảm '{order.Field}'.");
                continue;
            }

            if (!field.IsSortable)
            {
                errors.Add($"Trường '{order.Field}' không được phép sắp xếp.");
            }
        }

        return errors.Count == 0
            ? Success()
            : Failure(errors);
    }

    private static void ValidateMetric(
        AIQueryMetric? metric,
        AIQueryEntity entity,
        HashSet<string> aliases,
        List<string> errors)
    {
        if (metric is null)
        {
            errors.Add("Metric không được để trống.");
            return;
        }

        var function = metric.Function?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(function)
            || !ValidMetricFunctions.Contains(function))
        {
            errors.Add($"Metric function '{metric.Function}' không hợp lệ.");
            return;
        }

        if (string.IsNullOrWhiteSpace(metric.Alias))
        {
            errors.Add("Mỗi Metric phải có Alias.");
        }
        else if (!IsValidAlias(metric.Alias))
        {
            errors.Add($"Metric Alias '{metric.Alias}' không hợp lệ.");
        }
        else if (!aliases.Add(metric.Alias))
        {
            errors.Add($"Metric Alias '{metric.Alias}' bị trùng.");
        }

        if (string.IsNullOrWhiteSpace(metric.Field))
        {
            if (function == "count")
                return;

            errors.Add($"Metric '{function}' bắt buộc phải có Field.");
            return;
        }

        var field = FindField(entity, metric.Field);

        if (field is null)
        {
            errors.Add($"Metric field '{metric.Field}' không tồn tại.");
            return;
        }

        if (field.IsSensitive)
        {
            errors.Add($"Không được thống kê trường nhạy cảm '{metric.Field}'.");
            return;
        }

        if (function is "sum" or "avg"
            && field.DataType != "number")
        {
            errors.Add($"Metric '{function}' chỉ áp dụng cho trường number.");
        }
    }

    private static void ValidateFilter(
        AIQueryFilter? filter,
        AIQueryEntity entity,
        List<string> errors)
    {
        if (filter is null)
        {
            errors.Add("Filter không được để trống.");
            return;
        }

        var field = FindField(entity, filter.Field);

        if (field is null)
        {
            errors.Add($"Filter field '{filter.Field}' không tồn tại.");
            return;
        }

        if (field.IsSensitive)
        {
            errors.Add($"Không được lọc theo trường nhạy cảm '{filter.Field}'.");
            return;
        }

        var operation = filter.Operator?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(operation)
            || !field.AllowedOperators.Contains(
                operation,
                StringComparer.OrdinalIgnoreCase))
        {
            errors.Add(
                $"Operator '{filter.Operator}' không được phép sử dụng cho '{filter.Field}'.");
            return;
        }

        if (operation is "is_null" or "is_not_null")
            return;

        if (filter.Value is null)
        {
            errors.Add($"Filter '{filter.Field}' thiếu giá trị.");
            return;
        }

        if (operation == "in")
        {
            var values = GetArrayValues(filter.Value);

            if (values is null || values.Count == 0 || values.Count > 100)
            {
                errors.Add($"Filter IN của '{filter.Field}' phải có từ 1 đến 100 giá trị.");
                return;
            }

            foreach (var value in values)
            {
                if (!IsValidValue(value, field.DataType))
                {
                    errors.Add($"Một giá trị IN không đúng kiểu dữ liệu '{field.DataType}'.");
                    break;
                }
            }

            return;
        }

        if (ComparableOperators.Contains(operation)
            && field.DataType is not ("number" or "date"))
        {
            errors.Add(
                $"Operator '{operation}' không hỗ trợ kiểu '{field.DataType}'.");
            return;
        }

        if (operation is "contains" or "starts_with"
            && field.DataType != "string")
        {
            errors.Add($"Operator '{operation}' chỉ hỗ trợ kiểu string.");
            return;
        }

        if (!IsValidValue(filter.Value, field.DataType))
        {
            errors.Add(
                $"Giá trị của Filter '{filter.Field}' không đúng kiểu '{field.DataType}'.");
        }
    }

    private static AIQueryField? FindField(
        AIQueryEntity entity,
        string? fieldName)
    {
        if (string.IsNullOrWhiteSpace(fieldName))
            return null;

        return entity.Fields.FirstOrDefault(
            x => string.Equals(
                x.Name,
                fieldName.Trim(),
                StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsValidAlias(string alias)
    {
        if (string.IsNullOrWhiteSpace(alias) || alias.Length > 50)
            return false;

        return alias.All(c =>
            char.IsAsciiLetterOrDigit(c) || c == '_');
    }

    /// <summary>
    /// Kiểm tra giá trị theo kiểu dữ liệu của Schema.
    /// Hỗ trợ cả JsonElement và kiểu CLR thông thường.
    /// </summary>
    private static bool IsValidValue(object? value, string dataType)
    {
        if (value is null)
            return false;

        if (value is JsonElement json)
        {
            return json.ValueKind switch
            {
                JsonValueKind.Null => false,

                JsonValueKind.String => ValidateStringValue(
                    json.GetString(), dataType),

                JsonValueKind.Number => dataType == "number"
                    && json.TryGetDecimal(out _),

                JsonValueKind.True or JsonValueKind.False =>
                    dataType == "boolean",

                _ => false
            };
        }

        return dataType switch
        {
            "string" => value is string s
                && !string.IsNullOrWhiteSpace(s)
                && s.Length <= 1000,

            "guid" => value is Guid
                || (value is string guid && Guid.TryParse(guid, out _)),

            "number" => IsNumeric(value),

            "date" => value is DateTime
                || value is DateTimeOffset
                || (value is string date
                    && DateTimeOffset.TryParse(
                        date,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out _)),

            "boolean" => value is bool,

            _ => false
        };
    }

    private static bool ValidateStringValue(
        string? value,
        string dataType)
    {
        if (value is null)
            return false;

        return dataType switch
        {
            "string" => !string.IsNullOrWhiteSpace(value)
                && value.Length <= 1000,

            "guid" => Guid.TryParse(value, out _),

            "date" => DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out _),

            _ => false
        };
    }

    private static bool IsNumeric(object value)
    {
        return value is byte
            or sbyte
            or short
            or ushort
            or int
            or uint
            or long
            or ulong
            or float
            or double
            or decimal;
    }

    private static List<object?>? GetArrayValues(object value)
    {
        if (value is JsonElement json
            && json.ValueKind == JsonValueKind.Array)
        {
            return json.EnumerateArray()
                .Select(x => (object?)x)
                .ToList();
        }

        if (value is IEnumerable<object?> values)
            return values.ToList();

        return null;
    }

    private static AIQueryPlanValidationResult Success()
    {
        return new AIQueryPlanValidationResult(
            true,
            Array.Empty<string>());
    }

    private static AIQueryPlanValidationResult Failure(
        List<string> errors)
    {
        return new AIQueryPlanValidationResult(false, errors);
    }
}

/// <summary>
/// Kết quả kiểm tra Query Plan.
/// </summary>
public sealed record AIQueryPlanValidationResult(
    bool IsValid,
    IReadOnlyList<string> Errors);
