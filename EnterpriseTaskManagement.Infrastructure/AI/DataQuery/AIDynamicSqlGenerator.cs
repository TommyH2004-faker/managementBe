using System.Globalization;
using System.Text.Json;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;

namespace EnterpriseTaskManagement.Infrastructure.AI.DataQuery;

/// <summary>
/// Sinh SELECT SQL từ Query Plan đã được validate.
/// Tên bảng/cột chỉ lấy từ AISchemaProvider.
/// Giá trị filter luôn được parameter hóa.
/// </summary>
public sealed class AIDynamicSqlGenerator
{
    private static readonly HashSet<string> ValidMetricFunctions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "COUNT",
            "SUM",
            "AVG",
            "MIN",
            "MAX"
        };

    private readonly IAISchemaProvider _schemaProvider;

    public AIDynamicSqlGenerator(IAISchemaProvider schemaProvider)
    {
        _schemaProvider = schemaProvider;
    }

    public GeneratedAIQuery Generate(
        AIQueryPlan plan,
        AIDataScope scope)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scope);

        if (plan.Route is not ("sql" or "hybrid"))
        {
            throw new InvalidOperationException(
                "Chỉ Query Plan có route = sql hoặc hybrid mới được sinh SQL.");
        }

        var schema = _schemaProvider.GetSchema();

        var entity = schema.Entities.FirstOrDefault(x =>
            string.Equals(
                x.Name,
                plan.Entity,
                StringComparison.OrdinalIgnoreCase));

        if (entity is null)
        {
            throw new InvalidOperationException(
                $"Entity '{plan.Entity}' không nằm trong schema cho phép.");
        }

        var parameters = new Dictionary<string, object?>(
            StringComparer.OrdinalIgnoreCase);

        var selectParts = BuildSelectParts(plan, entity);
        var sql = new System.Text.StringBuilder();

        sql.Append("SELECT ");
        sql.Append(string.Join(", ", selectParts));
        sql.Append(" FROM ");
        sql.Append(QuoteIdentifier(entity.TableName));
        sql.Append(" AS t");

        var whereParts = new List<string>();

        // Quyền truy cập do backend xác định.
        AddDataScopePredicate(
            entity,
            plan,
            scope,
            whereParts,
            parameters);

        // Các filter do AI đề xuất.
        AddUserFilters(
            plan,
            entity,
            whereParts,
            parameters);

        if (whereParts.Count > 0)
        {
            sql.Append(" WHERE ");
            sql.Append(string.Join(" AND ", whereParts));
        }

        if (plan.GroupBy.Count > 0)
        {
            var groupColumns = plan.GroupBy
                .Select(fieldName =>
                    $"t.{QuoteIdentifier(GetField(entity, fieldName).ColumnName)}");

            sql.Append(" GROUP BY ");
            sql.Append(string.Join(", ", groupColumns));
        }

        AddOrderBy(sql, plan, entity);

        sql.Append(" LIMIT ");
        sql.Append(Math.Clamp(plan.Limit, 1, 100));

        return new GeneratedAIQuery(
            sql.ToString(),
            parameters);
    }

    private static List<string> BuildSelectParts(
        AIQueryPlan plan,
        AIQueryEntity entity)
    {
        var result = new List<string>();

        // Không có phép tổng hợp: chỉ SELECT các field trong whitelist.
        if (plan.Metrics.Count == 0)
        {
            var fields = plan.GroupBy.Count > 0
                ? plan.GroupBy
                : entity.Fields
                    .Where(x => !x.IsSensitive)
                    .Select(x => x.Name)
                    .ToList();

            foreach (var fieldName in fields.Distinct(
                         StringComparer.OrdinalIgnoreCase))
            {
                var field = GetField(entity, fieldName);

                result.Add(
                    $"t.{QuoteIdentifier(field.ColumnName)} " +
                    $"AS {QuoteIdentifier(field.Name)}");
            }

            return result;
        }

        // Nếu có GroupBy thì đưa các cột nhóm vào SELECT.
        foreach (var fieldName in plan.GroupBy)
        {
            var field = GetField(entity, fieldName);

            result.Add(
                $"t.{QuoteIdentifier(field.ColumnName)} " +
                $"AS {QuoteIdentifier(field.Name)}");
        }

        // Các phép tổng hợp (defense-in-depth: tự kiểm tra lại hàm tổng hợp hợp lệ).
        for (var i = 0; i < plan.Metrics.Count; i++)
        {
            var metric = plan.Metrics[i];

            if (string.IsNullOrWhiteSpace(metric.Function))
            {
                throw new InvalidOperationException(
                    "Metric Function không được để trống.");
            }

            var function = metric.Function.Trim().ToUpperInvariant();

            if (!ValidMetricFunctions.Contains(function))
            {
                throw new InvalidOperationException(
                    $"Hàm tổng hợp '{metric.Function}' không hợp lệ.");
            }

            string expression;

            if (function == "COUNT" &&
                string.IsNullOrWhiteSpace(metric.Field))
            {
                expression = "COUNT(*)";
            }
            else
            {
                if (string.IsNullOrWhiteSpace(metric.Field))
                {
                    throw new InvalidOperationException(
                        $"Metric '{metric.Function}' thiếu Field.");
                }

                var field = GetField(entity, metric.Field);

                expression =
                    $"{function}(t.{QuoteIdentifier(field.ColumnName)})";
            }

            var alias = string.IsNullOrWhiteSpace(metric.Alias)
                ? $"metric_{i}"
                : metric.Alias.Trim();

            result.Add(
                $"{expression} AS {QuoteIdentifier(alias)}");
        }

        return result;
    }

    private static void AddUserFilters(
        AIQueryPlan plan,
        AIQueryEntity entity,
        List<string> whereParts,
        Dictionary<string, object?> parameters)
    {
        for (var i = 0; i < plan.Filters.Count; i++)
        {
            var filter = plan.Filters[i];
            var field = GetField(entity, filter.Field);

            if (field.IsSensitive)
            {
                throw new InvalidOperationException(
                    $"Không được truy vấn field nhạy cảm '{field.Name}'.");
            }

            var column =
                $"t.{QuoteIdentifier(field.ColumnName)}";

            var parameterName = $"filter_{i}";
            var operation = filter.Operator.Trim().ToLowerInvariant();

            switch (operation)
            {
                case "is_null":
                    whereParts.Add($"{column} IS NULL");
                    break;

                case "is_not_null":
                    whereParts.Add($"{column} IS NOT NULL");
                    break;

                case "equals":
                    parameters[parameterName] =
                        ConvertValue(filter.Value, field.DataType);

                    whereParts.Add($"{column} = @{parameterName}");
                    break;

                case "not_equals":
                    parameters[parameterName] =
                        ConvertValue(filter.Value, field.DataType);

                    whereParts.Add($"{column} <> @{parameterName}");
                    break;

                case "greater_than":
                    AddComparison(">", filter, field, column,
                        parameterName, parameters, whereParts);
                    break;

                case "less_than":
                    AddComparison("<", filter, field, column,
                        parameterName, parameters, whereParts);
                    break;

                case "greater_than_or_equal":
                    AddComparison(">=", filter, field, column,
                        parameterName, parameters, whereParts);
                    break;

                case "less_than_or_equal":
                    AddComparison("<=", filter, field, column,
                        parameterName, parameters, whereParts);
                    break;

                case "contains":
                    parameters[parameterName] =
                        $"%{Convert.ToString(filter.Value, CultureInfo.InvariantCulture)}%";

                    whereParts.Add(
                        $"{column} ILIKE @{parameterName}");
                    break;

                case "starts_with":
                    parameters[parameterName] =
                        $"{Convert.ToString(filter.Value, CultureInfo.InvariantCulture)}%";

                    whereParts.Add(
                        $"{column} ILIKE @{parameterName}");
                    break;

                case "in":
                    var values = GetArrayValues(filter.Value);

                    if (values.Count == 0)
                    {
                        whereParts.Add("1 = 0");
                        break;
                    }

                    var inParameters = new List<string>();

                    for (var j = 0; j < values.Count; j++)
                    {
                        var itemParameter = $"{parameterName}_{j}";

                        parameters[itemParameter] =
                            ConvertValue(values[j], field.DataType);

                        inParameters.Add($"@{itemParameter}");
                    }

                    whereParts.Add(
                        $"{column} IN ({string.Join(", ", inParameters)})");
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Operator '{operation}' không được hỗ trợ.");
            }
        }
    }

    private static void AddComparison(
        string sqlOperator,
        AIQueryFilter filter,
        AIQueryField field,
        string column,
        string parameterName,
        Dictionary<string, object?> parameters,
        List<string> whereParts)
    {
        parameters[parameterName] =
            ConvertValue(filter.Value, field.DataType);

        whereParts.Add(
            $"{column} {sqlOperator} @{parameterName}");
    }

    private static void AddDataScopePredicate(
        AIQueryEntity entity,
        AIQueryPlan plan,
        AIDataScope scope,
        List<string> whereParts,
        Dictionary<string, object?> parameters)
    {
        switch (entity.Name.ToLowerInvariant())
        {
            case "project":
                if (!scope.CanAccessAllProjects)
                {
                    AddGuidScope(
                        "t.\"Id\"",
                        "scope_project",
                        scope.AllowedProjectIds,
                        whereParts,
                        parameters);
                }

                break;

            case "task":
                if (!scope.CanAccessAllProjects)
                {
                    AddGuidScope(
                        "t.\"ProjectId\"",
                        "scope_task_project",
                        scope.AllowedProjectIds,
                        whereParts,
                        parameters);
                }

                if (plan.IsPersonal)
                {
                    AddPersonalTaskFilter(scope, whereParts, parameters);
                }

                break;

            case "employee":
                if (!scope.CanAccessAllDepartments)
                {
                    if (scope.AllowedDepartmentIds.Count > 0)
                    {
                        AddGuidScope(
                            "t.\"DepartmentId\"",
                            "scope_employee_department",
                            scope.AllowedDepartmentIds,
                            whereParts,
                            parameters);
                    }
                    else if (scope.EmployeeId.HasValue)
                    {
                        parameters["scope_employee_id"] =
                            scope.EmployeeId.Value;

                        whereParts.Add(
                            "t.\"Id\" = @scope_employee_id");
                    }
                    else
                    {
                        whereParts.Add("1 = 0");
                    }
                }

                break;

            case "department":
                if (!scope.CanAccessAllDepartments)
                {
                    AddGuidScope(
                        "t.\"Id\"",
                        "scope_department",
                        scope.AllowedDepartmentIds,
                        whereParts,
                        parameters);
                }

                break;

            default:
                throw new InvalidOperationException(
                    $"Chưa cấu hình data scope cho entity '{entity.Name}'.");
        }
    }

    private static void AddPersonalTaskFilter(
        AIDataScope scope,
        List<string> whereParts,
        Dictionary<string, object?> parameters)
    {
        parameters["scope_user_id"] = scope.UserId;

        if (scope.EmployeeId.HasValue)
        {
            parameters["scope_employee_id"] = scope.EmployeeId.Value;
            whereParts.Add(
                "t.\"Id\" IN (SELECT ta.\"TaskId\" FROM \"TaskAssignments\" AS ta WHERE ta.\"IsActive\" = true AND (ta.\"EmployeeId\" = @scope_user_id OR ta.\"EmployeeId\" = @scope_employee_id))");
        }
        else
        {
            whereParts.Add(
                "t.\"Id\" IN (SELECT ta.\"TaskId\" FROM \"TaskAssignments\" AS ta WHERE ta.\"IsActive\" = true AND ta.\"EmployeeId\" = @scope_user_id)");
        }
    }

    private static void AddGuidScope(
        string column,
        string parameterPrefix,
        IEnumerable<Guid> ids,
        List<string> whereParts,
        Dictionary<string, object?> parameters)
    {
        var values = ids
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToList();

        if (values.Count == 0)
        {
            // Không có quyền trên bản ghi nào.
            whereParts.Add("1 = 0");
            return;
        }

        var names = new List<string>();

        for (var i = 0; i < values.Count; i++)
        {
            var name = $"{parameterPrefix}_{i}";

            parameters[name] = values[i];
            names.Add($"@{name}");
        }

        whereParts.Add(
            $"{column} IN ({string.Join(", ", names)})");
    }

    private static void AddOrderBy(
        System.Text.StringBuilder sql,
        AIQueryPlan plan,
        AIQueryEntity entity)
    {
        if (plan.OrderBy.Count == 0)
            return;

        var orderParts = new List<string>();

        foreach (var order in plan.OrderBy)
        {
            var direction =
                order.Direction.Equals(
                    "desc",
                    StringComparison.OrdinalIgnoreCase)
                    ? "DESC"
                    : "ASC";

            var metric = plan.Metrics.FirstOrDefault(x =>
                string.Equals(
                    x.Alias,
                    order.Field,
                    StringComparison.OrdinalIgnoreCase));

            if (metric is not null)
            {
                var alias = string.IsNullOrWhiteSpace(metric.Alias)
                    ? $"metric_{plan.Metrics.IndexOf(metric)}"
                    : metric.Alias.Trim();

                orderParts.Add(
                    $"{QuoteIdentifier(alias)} {direction}");

                continue;
            }

            var field = GetField(entity, order.Field);

            orderParts.Add(
                $"t.{QuoteIdentifier(field.ColumnName)} {direction}");
        }

        if (orderParts.Count > 0)
        {
            sql.Append(" ORDER BY ");
            sql.Append(string.Join(", ", orderParts));
        }
    }

    private static AIQueryField GetField(
        AIQueryEntity entity,
        string? fieldName)
    {
        if (string.IsNullOrWhiteSpace(fieldName))
        {
            throw new InvalidOperationException(
                "Tên field không được để trống.");
        }

        return entity.Fields.FirstOrDefault(x =>
                   string.Equals(
                       x.Name,
                       fieldName,
                       StringComparison.OrdinalIgnoreCase))
               ?? throw new InvalidOperationException(
                   $"Field '{fieldName}' không nằm trong schema '{entity.Name}'.");
    }

    private static object? ConvertValue(
        object? value,
        string dataType)
    {
        if (value is null)
            return null;

        if (value is JsonElement json)
        {
            value = json.ValueKind switch
            {
                JsonValueKind.String => json.GetString(),
                JsonValueKind.Number => json.GetDouble(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null,
                _ => json.ToString()
            };
        }

        return dataType.ToLowerInvariant() switch
        {
            "guid" => Guid.Parse(
                Convert.ToString(value, CultureInfo.InvariantCulture)!),

            "number" => Convert.ToDecimal(
                value,
                CultureInfo.InvariantCulture),

            "date" => DateTime.Parse(
                Convert.ToString(value, CultureInfo.InvariantCulture)!,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal),

            "boolean" => Convert.ToBoolean(
                value,
                CultureInfo.InvariantCulture),

            _ => Convert.ToString(
                value,
                CultureInfo.InvariantCulture)
        };
    }

    private static List<object?> GetArrayValues(object? value)
    {
        if (value is JsonElement json &&
            json.ValueKind == JsonValueKind.Array)
        {
            return json.EnumerateArray()
                .Select(x => (object?)x)
                .ToList();
        }

        if (value is System.Collections.IEnumerable enumerable &&
            value is not string)
        {
            return enumerable.Cast<object?>().ToList();
        }

        throw new InvalidOperationException(
            "Filter IN phải có một danh sách giá trị.");
    }

    private static string QuoteIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier) ||
            !System.Text.RegularExpressions.Regex.IsMatch(
                identifier,
                @"^[A-Za-z_][A-Za-z0-9_]*$"))
        {
            throw new InvalidOperationException(
                $"SQL identifier không hợp lệ: '{identifier}'.");
        }

        return $"\"{identifier}\"";
    }
}

/// <summary>
/// SQL và danh sách parameter đã được sinh.
/// </summary>
public sealed record GeneratedAIQuery(
    string Sql,
    IReadOnlyDictionary<string, object?> Parameters);