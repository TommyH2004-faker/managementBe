using Npgsql;

namespace EnterpriseTaskManagement.Tests;

internal static class PostgreSqlTestConnection
{
    public static string ResolveConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable("ETM_TEST_POSTGRES_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ETM_TEST_POSTGRES_CONNECTION_STRING to run PostgreSQL integration tests.");
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var host = builder.Host;
        var database = builder.Database;
        var isLoopbackHost = string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
                             host == "127.0.0.1" ||
                             host == "::1";
        var isTestDatabase = !string.IsNullOrWhiteSpace(database) &&
                             database.Contains("test", StringComparison.OrdinalIgnoreCase);

        if (!isLoopbackHost || !isTestDatabase)
        {
            throw new InvalidOperationException(
                "PostgreSQL integration tests require a loopback host and a database name containing 'test'.");
        }

        return builder.ConnectionString;
    }
}
