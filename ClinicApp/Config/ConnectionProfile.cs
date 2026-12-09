namespace ClinicApp.Config;

public enum DatabaseType { SQLite = 0, MySql = 1, SqlServer = 2, PostgreSql = 3, Oracle = 4 }

/// <summary>A saved database connection. Many may be saved; one is active.</summary>
public class ConnectionProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "اتصال جديد";
    public DatabaseType Type { get; set; } = DatabaseType.SQLite;

    // Server databases
    public string Host { get; set; } = "localhost";
    public int Port { get; set; }                // 0 = default port of the provider
    public string Database { get; set; } = "clinic";   // Oracle: service name
    public string Username { get; set; } = "";
    /// <summary>Encrypted with DPAPI (CurrentUser) when saved. Use SettingsStore.GetPassword/SetPassword.</summary>
    public string EncryptedPassword { get; set; } = "";
    public bool IntegratedSecurity { get; set; }       // SQL Server Windows auth
    public bool TrustServerCertificate { get; set; } = true;
    public int TimeoutSeconds { get; set; } = 15;
    /// <summary>Optional extra "key=value;..." appended to the generated connection string.</summary>
    public string ExtraOptions { get; set; } = "";
    /// <summary>If not empty, used as-is instead of the generated connection string.</summary>
    public string CustomConnectionString { get; set; } = "";

    // SQLite
    public string FilePath { get; set; } = "";  // empty = %AppData%\ClinicApp\clinic.db

    public override string ToString() => $"{Name} ({Type})";
}

public class AppSettings
{
    public string ClinicName { get; set; } = "عيادتي";
    public int DefaultAppointmentMinutes { get; set; } = 30;
    public TimeSpan WorkDayStart { get; set; } = new(8, 0, 0);
    public TimeSpan WorkDayEnd { get; set; } = new(20, 0, 0);
    public List<ConnectionProfile> Profiles { get; set; } = new();
    public Guid? ActiveProfileId { get; set; }
}

public class ConnectionTestResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string? ServerVersion { get; set; }
    public TimeSpan Elapsed { get; set; }
}
