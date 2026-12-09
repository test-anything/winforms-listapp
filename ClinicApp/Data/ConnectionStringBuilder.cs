using ClinicApp.Config;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using Npgsql;
using Oracle.ManagedDataAccess.Client;

namespace ClinicApp.Data;

public static class ConnectionStringBuilder
{
    public static int DefaultPort(DatabaseType t) => t switch
    {
        DatabaseType.MySql => 3306,
        DatabaseType.SqlServer => 1433,
        DatabaseType.PostgreSql => 5432,
        DatabaseType.Oracle => 1521,
        _ => 0
    };

    public static string Build(ConnectionProfile p)
    {
        if (!string.IsNullOrWhiteSpace(p.CustomConnectionString))
            return p.CustomConnectionString.Trim();

        var port = p.Port > 0 ? p.Port : DefaultPort(p.Type);
        var timeout = p.TimeoutSeconds > 0 ? p.TimeoutSeconds : 15;
        var password = SettingsStore.GetPassword(p);
        string cs;

        switch (p.Type)
        {
            case DatabaseType.SQLite:
            {
                var path = string.IsNullOrWhiteSpace(p.FilePath) ? SettingsStore.DefaultSqlitePath : p.FilePath.Trim();
                path = Path.GetFullPath(path);
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var b = new SqliteConnectionStringBuilder
                {
                    DataSource = path,
                    Mode = SqliteOpenMode.ReadWriteCreate,
                    ForeignKeys = true,
                    DefaultTimeout = timeout
                };
                cs = b.ConnectionString;
                break;
            }
            case DatabaseType.MySql:
            {
                var b = new MySqlConnectionStringBuilder
                {
                    Server = p.Host,
                    Port = (uint)port,
                    Database = p.Database,
                    UserID = p.Username,
                    Password = password,
                    ConnectionTimeout = (uint)timeout,
                    DefaultCommandTimeout = (uint)Math.Max(timeout, 30),
                    CharacterSet = "utf8mb4"
                };
                cs = b.ConnectionString;
                break;
            }
            case DatabaseType.SqlServer:
            {
                var b = new SqlConnectionStringBuilder
                {
                    DataSource = port == 1433 ? p.Host : $"{p.Host},{port}",
                    InitialCatalog = p.Database,
                    IntegratedSecurity = p.IntegratedSecurity,
                    TrustServerCertificate = p.TrustServerCertificate,
                    Encrypt = SqlConnectionEncryptOption.Optional,
                    ConnectTimeout = timeout
                };
                if (!p.IntegratedSecurity)
                {
                    b.UserID = p.Username;
                    b.Password = password;
                }
                cs = b.ConnectionString;
                break;
            }
            case DatabaseType.PostgreSql:
            {
                var b = new NpgsqlConnectionStringBuilder
                {
                    Host = p.Host,
                    Port = port,
                    Database = p.Database,
                    Username = p.Username,
                    Password = password,
                    Timeout = timeout,
                    CommandTimeout = Math.Max(timeout, 30)
                };
                cs = b.ConnectionString;
                break;
            }
            case DatabaseType.Oracle:
            {
                var b = new OracleConnectionStringBuilder
                {
                    DataSource = $"//{p.Host}:{port}/{p.Database}",
                    UserID = p.Username,
                    Password = password,
                    ConnectionTimeout = timeout
                };
                cs = b.ConnectionString;
                break;
            }
            default:
                throw new NotSupportedException($"Unsupported database type {p.Type}");
        }

        if (!string.IsNullOrWhiteSpace(p.ExtraOptions))
            cs = cs.TrimEnd(';') + ";" + p.ExtraOptions.Trim().TrimStart(';');
        return cs;
    }
}
