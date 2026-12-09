using System.Data.Common;
using System.Text.RegularExpressions;
using ClinicApp.Config;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using Npgsql;
using Oracle.ManagedDataAccess.Client;

namespace ClinicApp.Data;

/// <summary>A DDL step. For Oracle, <see cref="ExistsCheck"/> (a COUNT query) must return 0 for the statement to run.</summary>
internal sealed record DdlStep(string Sql, string? ExistsCheck = null);

/// <summary>Per-database differences (connection type, parameter prefix, DDL, identity retrieval, version query).</summary>
internal sealed class SqlDialect
{
    private static readonly Regex ParamRegex = new(@"@(\w+)", RegexOptions.Compiled);

    public DatabaseType Type { get; }
    private SqlDialect(DatabaseType type) => Type = type;

    public static SqlDialect For(DatabaseType type) => new(type);

    public DbConnection CreateConnection(string connectionString) => Type switch
    {
        DatabaseType.SQLite => new SqliteConnection(connectionString),
        DatabaseType.MySql => new MySqlConnection(connectionString),
        DatabaseType.SqlServer => new SqlConnection(connectionString),
        DatabaseType.PostgreSql => new NpgsqlConnection(connectionString),
        DatabaseType.Oracle => new OracleConnection(connectionString),
        _ => throw new NotSupportedException()
    };

    public char ParamPrefix => Type == DatabaseType.Oracle ? ':' : '@';

    /// <summary>Write SQL with '@name' placeholders; converts to ':name' for Oracle.</summary>
    public string Sql(string sql) =>
        Type == DatabaseType.Oracle ? ParamRegex.Replace(sql, ":$1") : sql;

    public string VersionQuery => Type switch
    {
        DatabaseType.SQLite => "select sqlite_version()",
        DatabaseType.MySql => "SELECT VERSION()",
        DatabaseType.SqlServer => "SELECT @@VERSION",
        DatabaseType.PostgreSql => "SELECT version()",
        _ => "SELECT banner FROM v$version WHERE ROWNUM = 1"
    };

    /// <summary>Convert a DateTime into the value to pass as a parameter.</summary>
    public object? Dt(DateTime? value)
    {
        if (value == null) return null;
        var v = DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified);
        return Type == DatabaseType.SQLite ? v.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) : v;
    }

    public IReadOnlyList<DdlStep> SchemaSteps() => Type switch
    {
        DatabaseType.SQLite => Sqlite(),
        DatabaseType.MySql => MySql(),
        DatabaseType.SqlServer => SqlServer(),
        DatabaseType.PostgreSql => Postgres(),
        _ => Oracle()
    };

    private static IReadOnlyList<DdlStep> Sqlite() => new DdlStep[]
    {
        new("""
            CREATE TABLE IF NOT EXISTS Patients (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL,
                Phone TEXT NULL,
                Gender INTEGER NOT NULL DEFAULT 0,
                BirthDate TEXT NULL,
                NationalId TEXT NULL,
                Address TEXT NULL,
                Notes TEXT NULL,
                CreatedAt TEXT NOT NULL)
            """),
        new("""
            CREATE TABLE IF NOT EXISTS Doctors (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL,
                Specialty TEXT NULL,
                Phone TEXT NULL,
                ConsultationFee NUMERIC NOT NULL DEFAULT 0,
                IsActive INTEGER NOT NULL DEFAULT 1)
            """),
        new("""
            CREATE TABLE IF NOT EXISTS Appointments (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PatientId INTEGER NOT NULL REFERENCES Patients(Id),
                DoctorId INTEGER NOT NULL REFERENCES Doctors(Id),
                StartTime TEXT NOT NULL,
                DurationMinutes INTEGER NOT NULL DEFAULT 30,
                Status INTEGER NOT NULL DEFAULT 0,
                Reason TEXT NULL,
                Notes TEXT NULL,
                Fee NUMERIC NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL)
            """),
        new("CREATE INDEX IF NOT EXISTS IX_Appointments_Doctor_Start ON Appointments (DoctorId, StartTime)"),
        new("CREATE INDEX IF NOT EXISTS IX_Appointments_Start ON Appointments (StartTime)"),
    };

    private static IReadOnlyList<DdlStep> MySql() => new DdlStep[]
    {
        new("""
            CREATE TABLE IF NOT EXISTS Patients (
                Id INT AUTO_INCREMENT PRIMARY KEY,
                FullName VARCHAR(200) NOT NULL,
                Phone VARCHAR(50) NULL,
                Gender INT NOT NULL DEFAULT 0,
                BirthDate DATE NULL,
                NationalId VARCHAR(50) NULL,
                Address VARCHAR(500) NULL,
                Notes VARCHAR(2000) NULL,
                CreatedAt DATETIME NOT NULL
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci
            """),
        new("""
            CREATE TABLE IF NOT EXISTS Doctors (
                Id INT AUTO_INCREMENT PRIMARY KEY,
                FullName VARCHAR(200) NOT NULL,
                Specialty VARCHAR(100) NULL,
                Phone VARCHAR(50) NULL,
                ConsultationFee DECIMAL(10,2) NOT NULL DEFAULT 0,
                IsActive INT NOT NULL DEFAULT 1
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci
            """),
        new("""
            CREATE TABLE IF NOT EXISTS Appointments (
                Id INT AUTO_INCREMENT PRIMARY KEY,
                PatientId INT NOT NULL,
                DoctorId INT NOT NULL,
                StartTime DATETIME NOT NULL,
                DurationMinutes INT NOT NULL DEFAULT 30,
                Status INT NOT NULL DEFAULT 0,
                Reason VARCHAR(500) NULL,
                Notes VARCHAR(2000) NULL,
                Fee DECIMAL(10,2) NOT NULL DEFAULT 0,
                CreatedAt DATETIME NOT NULL,
                INDEX IX_Appointments_Doctor_Start (DoctorId, StartTime),
                INDEX IX_Appointments_Start (StartTime),
                CONSTRAINT FK_Appointments_Patients FOREIGN KEY (PatientId) REFERENCES Patients(Id),
                CONSTRAINT FK_Appointments_Doctors FOREIGN KEY (DoctorId) REFERENCES Doctors(Id)
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci
            """),
    };

    private static IReadOnlyList<DdlStep> SqlServer() => new DdlStep[]
    {
        new("""
            IF OBJECT_ID(N'dbo.Patients', N'U') IS NULL
            CREATE TABLE dbo.Patients (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                FullName NVARCHAR(200) NOT NULL,
                Phone NVARCHAR(50) NULL,
                Gender INT NOT NULL DEFAULT 0,
                BirthDate DATE NULL,
                NationalId NVARCHAR(50) NULL,
                Address NVARCHAR(500) NULL,
                Notes NVARCHAR(2000) NULL,
                CreatedAt DATETIME2 NOT NULL)
            """),
        new("""
            IF OBJECT_ID(N'dbo.Doctors', N'U') IS NULL
            CREATE TABLE dbo.Doctors (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                FullName NVARCHAR(200) NOT NULL,
                Specialty NVARCHAR(100) NULL,
                Phone NVARCHAR(50) NULL,
                ConsultationFee DECIMAL(10,2) NOT NULL DEFAULT 0,
                IsActive INT NOT NULL DEFAULT 1)
            """),
        new("""
            IF OBJECT_ID(N'dbo.Appointments', N'U') IS NULL
            CREATE TABLE dbo.Appointments (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                PatientId INT NOT NULL CONSTRAINT FK_Appointments_Patients REFERENCES dbo.Patients(Id),
                DoctorId INT NOT NULL CONSTRAINT FK_Appointments_Doctors REFERENCES dbo.Doctors(Id),
                StartTime DATETIME2 NOT NULL,
                DurationMinutes INT NOT NULL DEFAULT 30,
                Status INT NOT NULL DEFAULT 0,
                Reason NVARCHAR(500) NULL,
                Notes NVARCHAR(2000) NULL,
                Fee DECIMAL(10,2) NOT NULL DEFAULT 0,
                CreatedAt DATETIME2 NOT NULL)
            """),
        new("""
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Appointments_Doctor_Start' AND object_id = OBJECT_ID(N'dbo.Appointments'))
            CREATE INDEX IX_Appointments_Doctor_Start ON dbo.Appointments (DoctorId, StartTime)
            """),
        new("""
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Appointments_Start' AND object_id = OBJECT_ID(N'dbo.Appointments'))
            CREATE INDEX IX_Appointments_Start ON dbo.Appointments (StartTime)
            """),
    };

    private static IReadOnlyList<DdlStep> Postgres() => new DdlStep[]
    {
        new("""
            CREATE TABLE IF NOT EXISTS Patients (
                Id SERIAL PRIMARY KEY,
                FullName VARCHAR(200) NOT NULL,
                Phone VARCHAR(50) NULL,
                Gender INT NOT NULL DEFAULT 0,
                BirthDate DATE NULL,
                NationalId VARCHAR(50) NULL,
                Address VARCHAR(500) NULL,
                Notes VARCHAR(2000) NULL,
                CreatedAt TIMESTAMP NOT NULL)
            """),
        new("""
            CREATE TABLE IF NOT EXISTS Doctors (
                Id SERIAL PRIMARY KEY,
                FullName VARCHAR(200) NOT NULL,
                Specialty VARCHAR(100) NULL,
                Phone VARCHAR(50) NULL,
                ConsultationFee NUMERIC(10,2) NOT NULL DEFAULT 0,
                IsActive INT NOT NULL DEFAULT 1)
            """),
        new("""
            CREATE TABLE IF NOT EXISTS Appointments (
                Id SERIAL PRIMARY KEY,
                PatientId INT NOT NULL REFERENCES Patients(Id),
                DoctorId INT NOT NULL REFERENCES Doctors(Id),
                StartTime TIMESTAMP NOT NULL,
                DurationMinutes INT NOT NULL DEFAULT 30,
                Status INT NOT NULL DEFAULT 0,
                Reason VARCHAR(500) NULL,
                Notes VARCHAR(2000) NULL,
                Fee NUMERIC(10,2) NOT NULL DEFAULT 0,
                CreatedAt TIMESTAMP NOT NULL)
            """),
        new("CREATE INDEX IF NOT EXISTS IX_Appointments_Doctor_Start ON Appointments (DoctorId, StartTime)"),
        new("CREATE INDEX IF NOT EXISTS IX_Appointments_Start ON Appointments (StartTime)"),
    };

    private static IReadOnlyList<DdlStep> Oracle() => new DdlStep[]
    {
        new("""
            CREATE TABLE Patients (
                Id NUMBER(10) GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                FullName NVARCHAR2(200) NOT NULL,
                Phone NVARCHAR2(50) NULL,
                Gender NUMBER(2) DEFAULT 0 NOT NULL,
                BirthDate DATE NULL,
                NationalId NVARCHAR2(50) NULL,
                Address NVARCHAR2(500) NULL,
                Notes NVARCHAR2(1000) NULL,
                CreatedAt TIMESTAMP NOT NULL)
            """, "SELECT COUNT(*) FROM user_tables WHERE table_name = 'PATIENTS'"),
        new("""
            CREATE TABLE Doctors (
                Id NUMBER(10) GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                FullName NVARCHAR2(200) NOT NULL,
                Specialty NVARCHAR2(100) NULL,
                Phone NVARCHAR2(50) NULL,
                ConsultationFee NUMBER(10,2) DEFAULT 0 NOT NULL,
                IsActive NUMBER(1) DEFAULT 1 NOT NULL)
            """, "SELECT COUNT(*) FROM user_tables WHERE table_name = 'DOCTORS'"),
        new("""
            CREATE TABLE Appointments (
                Id NUMBER(10) GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                PatientId NUMBER(10) NOT NULL REFERENCES Patients(Id),
                DoctorId NUMBER(10) NOT NULL REFERENCES Doctors(Id),
                StartTime TIMESTAMP NOT NULL,
                DurationMinutes NUMBER(5) DEFAULT 30 NOT NULL,
                Status NUMBER(2) DEFAULT 0 NOT NULL,
                Reason NVARCHAR2(500) NULL,
                Notes NVARCHAR2(1000) NULL,
                Fee NUMBER(10,2) DEFAULT 0 NOT NULL,
                CreatedAt TIMESTAMP NOT NULL)
            """, "SELECT COUNT(*) FROM user_tables WHERE table_name = 'APPOINTMENTS'"),
        new("CREATE INDEX IX_APPT_DOCTOR_START ON Appointments (DoctorId, StartTime)",
            "SELECT COUNT(*) FROM user_indexes WHERE index_name = 'IX_APPT_DOCTOR_START'"),
        new("CREATE INDEX IX_APPT_START ON Appointments (StartTime)",
            "SELECT COUNT(*) FROM user_indexes WHERE index_name = 'IX_APPT_START'"),
    };
}
