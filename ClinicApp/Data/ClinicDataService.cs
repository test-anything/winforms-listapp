using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using ClinicApp.Config;
using ClinicApp.Models;
using Dapper;
using Microsoft.Data.SqlClient;
using MySqlConnector;
using Npgsql;

namespace ClinicApp.Data;

public sealed class ClinicDataService : IClinicDataService
{
    private readonly SqlDialect _d;
    private readonly string _connStr;

    public ConnectionProfile Profile { get; }

    public ClinicDataService(ConnectionProfile profile)
    {
        Profile = profile ?? throw new ArgumentNullException(nameof(profile));
        _d = SqlDialect.For(profile.Type);
        _connStr = ConnectionStringBuilder.Build(profile);
    }

    // SQLite NUMERIC columns may come back as Int64 or Double depending on the value, so fees are read as object.
    private static decimal ToDecimal(object? v) =>
        v == null || v is DBNull ? 0m : Convert.ToDecimal(v, CultureInfo.InvariantCulture);

    // ---------- row DTOs (loose numeric types so every provider maps cleanly) ----------

    private sealed class PatientRow
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public int Gender { get; set; }
        public DateTime? BirthDate { get; set; }
        public string? NationalId { get; set; }
        public string? Address { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }

        public Patient ToModel() => new()
        {
            Id = Id, FullName = FullName, Phone = Phone, Gender = (Gender)Gender, BirthDate = BirthDate,
            NationalId = NationalId, Address = Address, Notes = Notes, CreatedAt = CreatedAt
        };
    }

    private sealed class DoctorRow
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string? Specialty { get; set; }
        public string? Phone { get; set; }
        public object? ConsultationFee { get; set; }
        public int IsActive { get; set; }

        public Doctor ToModel() => new()
        {
            Id = Id, FullName = FullName, Specialty = Specialty, Phone = Phone,
            ConsultationFee = ToDecimal(ConsultationFee), IsActive = IsActive != 0
        };
    }

    private sealed class AppointmentRow
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public int DoctorId { get; set; }
        public DateTime StartTime { get; set; }
        public int DurationMinutes { get; set; }
        public int Status { get; set; }
        public string? Reason { get; set; }
        public string? Notes { get; set; }
        public object? Fee { get; set; }
        public DateTime CreatedAt { get; set; }
        public string PatientName { get; set; } = "";
        public string? PatientPhone { get; set; }
        public string DoctorName { get; set; } = "";

        public Appointment ToModel() => new()
        {
            Id = Id, PatientId = PatientId, DoctorId = DoctorId, StartTime = StartTime,
            DurationMinutes = DurationMinutes, Status = (AppointmentStatus)Status, Reason = Reason,
            Notes = Notes, Fee = ToDecimal(Fee), CreatedAt = CreatedAt, PatientName = PatientName,
            PatientPhone = PatientPhone, DoctorName = DoctorName
        };
    }

    private sealed class SlotRow
    {
        public DateTime StartTime { get; set; }
        public int DurationMinutes { get; set; }
    }

    // ---------- helpers ----------

    private async Task<DbConnection> OpenAsync(CancellationToken ct)
    {
        var conn = _d.CreateConnection(_connStr);
        try
        {
            await conn.OpenAsync(ct).ConfigureAwait(false);
            return conn;
        }
        catch
        {
            await conn.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private CommandDefinition Cmd(string sql, object? param, CancellationToken ct, DbTransaction? tx = null) =>
        new(_d.Sql(sql), param, tx, cancellationToken: ct);

    private static string Like(string s) => "%" + s.Trim().ToLowerInvariant() + "%";

    private async Task<int> InsertAsync(DbConnection conn, string table, Dictionary<string, object?> values, CancellationToken ct)
    {
        var cols = string.Join(", ", values.Keys);
        var vals = string.Join(", ", values.Keys.Select(k => "@" + k));
        var p = new DynamicParameters();
        foreach (var kv in values) p.Add(kv.Key, kv.Value);

        switch (_d.Type)
        {
            case DatabaseType.SQLite:
            {
                var id = await conn.ExecuteScalarAsync<long>(Cmd(
                    $"INSERT INTO {table} ({cols}) VALUES ({vals}); SELECT last_insert_rowid()", p, ct)).ConfigureAwait(false);
                return (int)id;
            }
            case DatabaseType.MySql:
            {
                var id = await conn.ExecuteScalarAsync<long>(Cmd(
                    $"INSERT INTO {table} ({cols}) VALUES ({vals}); SELECT LAST_INSERT_ID()", p, ct)).ConfigureAwait(false);
                return (int)id;
            }
            case DatabaseType.SqlServer:
                return await conn.ExecuteScalarAsync<int>(Cmd(
                    $"INSERT INTO {table} ({cols}) OUTPUT INSERTED.Id VALUES ({vals})", p, ct)).ConfigureAwait(false);
            case DatabaseType.PostgreSql:
                return await conn.ExecuteScalarAsync<int>(Cmd(
                    $"INSERT INTO {table} ({cols}) VALUES ({vals}) RETURNING Id", p, ct)).ConfigureAwait(false);
            default: // Oracle
            {
                p.Add("NewId", dbType: DbType.Int32, direction: ParameterDirection.Output);
                await conn.ExecuteAsync(Cmd(
                    $"INSERT INTO {table} ({cols}) VALUES ({vals}) RETURNING Id INTO @NewId", p, ct)).ConfigureAwait(false);
                var raw = p.Get<object>("NewId");
                return int.Parse(Convert.ToString(raw, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);
            }
        }
    }

    // ---------- connection / schema ----------

    public async Task<ConnectionTestResult> TestConnectionAsync(CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            await using var conn = await OpenAsync(ct).ConfigureAwait(false);
            string? version;
            try
            {
                version = Convert.ToString(await conn.ExecuteScalarAsync(Cmd(_d.VersionQuery, null, ct)).ConfigureAwait(false));
            }
            catch when (_d.Type == DatabaseType.Oracle)
            {
                version = conn.ServerVersion;
            }
            if (string.IsNullOrWhiteSpace(version)) version = conn.ServerVersion;
            version = version?.Replace("\r", " ").Replace("\n", " ").Trim();
            sw.Stop();
            return new ConnectionTestResult
            {
                Success = true,
                Message = "تم الاتصال بنجاح",
                ServerVersion = version,
                Elapsed = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ConnectionTestResult
            {
                Success = false,
                Message = FriendlyError(ex),
                Elapsed = sw.Elapsed
            };
        }
    }

    private static string FriendlyError(Exception ex)
    {
        if (ex is OperationCanceledException) return "تم إلغاء العملية";
        var inner = ex is AggregateException ag && ag.InnerException != null ? ag.InnerException : ex;
        var msg = inner.Message;
        var head = inner switch
        {
            MySqlException { ErrorCode: MySqlErrorCode.AccessDenied } => "فشل تسجيل الدخول: اسم المستخدم أو كلمة المرور غير صحيحة",
            MySqlException { ErrorCode: MySqlErrorCode.UnknownDatabase } => "قاعدة البيانات غير موجودة",
            SqlException { Number: 18456 } => "فشل تسجيل الدخول: اسم المستخدم أو كلمة المرور غير صحيحة",
            SqlException { Number: 4060 } => "قاعدة البيانات غير موجودة",
            PostgresException { SqlState: "28P01" } => "فشل تسجيل الدخول: كلمة المرور غير صحيحة",
            PostgresException { SqlState: "3D000" } => "قاعدة البيانات غير موجودة",
            _ when inner.GetType().Name.Contains("Timeout", StringComparison.OrdinalIgnoreCase) => "انتهت مهلة الاتصال بالخادم",
            _ when IsNetworkError(inner)
                => "تعذر الوصول إلى الخادم، تأكد من العنوان والمنفذ وأن الخادم يعمل",
            ArgumentException or FormatException or KeyNotFoundException => "إعدادات الاتصال غير صحيحة",
            _ => "فشل الاتصال بقاعدة البيانات"
        };
        return $"{head}\n{msg}";
    }

    private static bool IsNetworkError(Exception ex)
    {
        for (var e = ex; e != null; e = e.InnerException)
        {
            if (e is System.Net.Sockets.SocketException) return true;
            var m = e.Message;
            if (m.Contains("Unable to connect to any of the specified MySQL hosts", StringComparison.OrdinalIgnoreCase) ||
                m.Contains("network-related or instance-specific", StringComparison.OrdinalIgnoreCase) ||
                m.Contains("Failed to connect to", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    public async Task EnsureSchemaAsync(CancellationToken ct = default)
    {
        DbConnection conn;
        try
        {
            conn = await OpenAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsMissingDatabase(ex))
        {
            await CreateDatabaseAsync(ct).ConfigureAwait(false);
            conn = await OpenAsync(ct).ConfigureAwait(false);
        }

        await using (conn)
        {
            foreach (var step in _d.SchemaSteps())
            {
                ct.ThrowIfCancellationRequested();
                if (step.ExistsCheck != null)
                {
                    var n = await conn.ExecuteScalarAsync<int>(Cmd(step.ExistsCheck, null, ct)).ConfigureAwait(false);
                    if (n > 0) continue;
                }
                await conn.ExecuteAsync(Cmd(step.Sql, null, ct)).ConfigureAwait(false);
            }
        }
    }

    private bool IsMissingDatabase(Exception ex) => _d.Type switch
    {
        DatabaseType.MySql => ex is MySqlException { ErrorCode: MySqlErrorCode.UnknownDatabase },
        DatabaseType.SqlServer => ex is SqlException { Number: 4060 },
        DatabaseType.PostgreSql => ex is PostgresException { SqlState: "3D000" },
        _ => false
    };

    private async Task CreateDatabaseAsync(CancellationToken ct)
    {
        switch (_d.Type)
        {
            case DatabaseType.MySql:
            {
                var b = new MySqlConnectionStringBuilder(_connStr);
                var db = b.Database;
                b.Database = "";
                await using var c = new MySqlConnection(b.ConnectionString);
                await c.OpenAsync(ct).ConfigureAwait(false);
                await c.ExecuteAsync(new CommandDefinition(
                    $"CREATE DATABASE IF NOT EXISTS `{db.Replace("`", "``")}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci",
                    cancellationToken: ct)).ConfigureAwait(false);
                break;
            }
            case DatabaseType.SqlServer:
            {
                var b = new SqlConnectionStringBuilder(_connStr);
                var db = b.InitialCatalog;
                b.InitialCatalog = "master";
                await using var c = new SqlConnection(b.ConnectionString);
                await c.OpenAsync(ct).ConfigureAwait(false);
                var q = db.Replace("]", "]]");
                await c.ExecuteAsync(new CommandDefinition(
                    $"IF DB_ID(@n) IS NULL CREATE DATABASE [{q}]",
                    new { n = db }, cancellationToken: ct)).ConfigureAwait(false);
                break;
            }
            case DatabaseType.PostgreSql:
            {
                var b = new NpgsqlConnectionStringBuilder(_connStr);
                var db = b.Database ?? "";
                b.Database = "postgres";
                await using var c = new NpgsqlConnection(b.ConnectionString);
                await c.OpenAsync(ct).ConfigureAwait(false);
                var exists = await c.ExecuteScalarAsync<int>(new CommandDefinition(
                    "SELECT COUNT(*) FROM pg_database WHERE datname = @n", new { n = db }, cancellationToken: ct)).ConfigureAwait(false);
                if (exists == 0)
                    await c.ExecuteAsync(new CommandDefinition(
                        $"CREATE DATABASE \"{db.Replace("\"", "\"\"")}\" ENCODING 'UTF8'", cancellationToken: ct)).ConfigureAwait(false);
                break;
            }
        }
    }

    public async Task SeedSampleDataAsync(CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var count = await conn.ExecuteScalarAsync<int>(Cmd("SELECT COUNT(*) FROM Doctors", null, ct)).ConfigureAwait(false);
        if (count > 0) return;

        var docs = new[]
        {
            new Doctor { FullName = "د. أحمد الحسن", Specialty = "باطنية", Phone = "0500000001", ConsultationFee = 150m, IsActive = true },
            new Doctor { FullName = "د. سارة المنصور", Specialty = "أطفال", Phone = "0500000002", ConsultationFee = 120m, IsActive = true },
            new Doctor { FullName = "د. خالد العمر", Specialty = "أسنان", Phone = "0500000003", ConsultationFee = 200m, IsActive = true },
        };
        foreach (var d in docs) await InsertDoctorAsync(conn, d, ct).ConfigureAwait(false);
    }

    // ---------- patients ----------

    private const string PatientCols = "Id, FullName, Phone, Gender, BirthDate, NationalId, Address, Notes, CreatedAt";

    public async Task<List<Patient>> GetPatientsAsync(string? search = null, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var sql = $"SELECT {PatientCols} FROM Patients";
        var p = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += " WHERE LOWER(FullName) LIKE @s OR LOWER(Phone) LIKE @s OR LOWER(NationalId) LIKE @s";
            p.Add("s", Like(search));
        }
        sql += " ORDER BY FullName";
        var rows = await conn.QueryAsync<PatientRow>(Cmd(sql, p, ct)).ConfigureAwait(false);
        return rows.Select(r => r.ToModel()).ToList();
    }

    public async Task<Patient?> GetPatientAsync(int id, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var row = await conn.QueryFirstOrDefaultAsync<PatientRow>(
            Cmd($"SELECT {PatientCols} FROM Patients WHERE Id = @id", new { id }, ct)).ConfigureAwait(false);
        return row?.ToModel();
    }

    public async Task<int> AddPatientAsync(Patient p, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var created = p.CreatedAt == default ? DateTime.Now : p.CreatedAt;
        return await InsertAsync(conn, "Patients", new Dictionary<string, object?>
        {
            ["FullName"] = p.FullName,
            ["Phone"] = p.Phone,
            ["Gender"] = (int)p.Gender,
            ["BirthDate"] = _d.Dt(p.BirthDate),
            ["NationalId"] = p.NationalId,
            ["Address"] = p.Address,
            ["Notes"] = p.Notes,
            ["CreatedAt"] = _d.Dt(created)
        }, ct).ConfigureAwait(false);
    }

    public async Task UpdatePatientAsync(Patient p, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var args = new DynamicParameters();
        args.Add("FullName", p.FullName);
        args.Add("Phone", p.Phone);
        args.Add("Gender", (int)p.Gender);
        args.Add("BirthDate", _d.Dt(p.BirthDate));
        args.Add("NationalId", p.NationalId);
        args.Add("Address", p.Address);
        args.Add("Notes", p.Notes);
        args.Add("Id", p.Id);
        await conn.ExecuteAsync(Cmd(
            "UPDATE Patients SET FullName=@FullName, Phone=@Phone, Gender=@Gender, BirthDate=@BirthDate, " +
            "NationalId=@NationalId, Address=@Address, Notes=@Notes WHERE Id=@Id", args, ct)).ConfigureAwait(false);
    }

    public async Task DeletePatientAsync(int id, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var n = await conn.ExecuteScalarAsync<int>(Cmd(
            "SELECT COUNT(*) FROM Appointments WHERE PatientId = @id", new { id }, ct)).ConfigureAwait(false);
        if (n > 0) throw new InvalidOperationException("لا يمكن حذف المريض لوجود مواعيد مرتبطة به");
        await conn.ExecuteAsync(Cmd("DELETE FROM Patients WHERE Id = @id", new { id }, ct)).ConfigureAwait(false);
    }

    // ---------- doctors ----------

    private const string DoctorCols = "Id, FullName, Specialty, Phone, ConsultationFee, IsActive";

    public async Task<List<Doctor>> GetDoctorsAsync(bool activeOnly = false, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var sql = $"SELECT {DoctorCols} FROM Doctors" + (activeOnly ? " WHERE IsActive = 1" : "") + " ORDER BY FullName";
        var rows = await conn.QueryAsync<DoctorRow>(Cmd(sql, null, ct)).ConfigureAwait(false);
        return rows.Select(r => r.ToModel()).ToList();
    }

    private Task<int> InsertDoctorAsync(DbConnection conn, Doctor d, CancellationToken ct) =>
        InsertAsync(conn, "Doctors", new Dictionary<string, object?>
        {
            ["FullName"] = d.FullName,
            ["Specialty"] = d.Specialty,
            ["Phone"] = d.Phone,
            ["ConsultationFee"] = d.ConsultationFee,
            ["IsActive"] = d.IsActive ? 1 : 0
        }, ct);

    public async Task<int> AddDoctorAsync(Doctor d, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        return await InsertDoctorAsync(conn, d, ct).ConfigureAwait(false);
    }

    public async Task UpdateDoctorAsync(Doctor d, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var args = new DynamicParameters();
        args.Add("FullName", d.FullName);
        args.Add("Specialty", d.Specialty);
        args.Add("Phone", d.Phone);
        args.Add("ConsultationFee", d.ConsultationFee);
        args.Add("IsActive", d.IsActive ? 1 : 0);
        args.Add("Id", d.Id);
        await conn.ExecuteAsync(Cmd(
            "UPDATE Doctors SET FullName=@FullName, Specialty=@Specialty, Phone=@Phone, " +
            "ConsultationFee=@ConsultationFee, IsActive=@IsActive WHERE Id=@Id", args, ct)).ConfigureAwait(false);
    }

    public async Task DeleteDoctorAsync(int id, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var n = await conn.ExecuteScalarAsync<int>(Cmd(
            "SELECT COUNT(*) FROM Appointments WHERE DoctorId = @id", new { id }, ct)).ConfigureAwait(false);
        if (n > 0) throw new InvalidOperationException("لا يمكن حذف الطبيب لوجود مواعيد مرتبطة به");
        await conn.ExecuteAsync(Cmd("DELETE FROM Doctors WHERE Id = @id", new { id }, ct)).ConfigureAwait(false);
    }

    // ---------- appointments ----------

    private const string AppointmentSelect =
        "SELECT a.Id, a.PatientId, a.DoctorId, a.StartTime, a.DurationMinutes, a.Status, a.Reason, a.Notes, a.Fee, a.CreatedAt, " +
        "p.FullName AS PatientName, p.Phone AS PatientPhone, d.FullName AS DoctorName " +
        "FROM Appointments a INNER JOIN Patients p ON p.Id = a.PatientId INNER JOIN Doctors d ON d.Id = a.DoctorId";

    public async Task<List<Appointment>> GetAppointmentsAsync(AppointmentFilter filter, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        return await QueryAppointmentsAsync(conn, filter, ct).ConfigureAwait(false);
    }

    private async Task<List<Appointment>> QueryAppointmentsAsync(DbConnection conn, AppointmentFilter? filter, CancellationToken ct)
    {
        var where = new List<string>();
        var p = new DynamicParameters();
        if (filter != null)
        {
            if (filter.From.HasValue) { where.Add("a.StartTime >= @pFrom"); p.Add("pFrom", _d.Dt(filter.From)); }
            if (filter.To.HasValue) { where.Add("a.StartTime < @pTo"); p.Add("pTo", _d.Dt(filter.To)); }
            if (filter.DoctorId.HasValue) { where.Add("a.DoctorId = @DoctorId"); p.Add("DoctorId", filter.DoctorId.Value); }
            if (filter.PatientId.HasValue) { where.Add("a.PatientId = @PatientId"); p.Add("PatientId", filter.PatientId.Value); }
            if (filter.Status.HasValue) { where.Add("a.Status = @Status"); p.Add("Status", (int)filter.Status.Value); }
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                where.Add("(LOWER(p.FullName) LIKE @Search OR LOWER(p.Phone) LIKE @Search OR LOWER(a.Reason) LIKE @Search)");
                p.Add("Search", Like(filter.Search));
            }
        }
        var sql = new StringBuilder(AppointmentSelect);
        if (where.Count > 0) sql.Append(" WHERE ").Append(string.Join(" AND ", where));
        sql.Append(" ORDER BY a.StartTime, a.Id");
        var rows = await conn.QueryAsync<AppointmentRow>(Cmd(sql.ToString(), p, ct)).ConfigureAwait(false);
        return rows.Select(r => r.ToModel()).ToList();
    }

    public async Task<int> AddAppointmentAsync(Appointment a, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var created = a.CreatedAt == default ? DateTime.Now : a.CreatedAt;
        return await InsertAsync(conn, "Appointments", new Dictionary<string, object?>
        {
            ["PatientId"] = a.PatientId,
            ["DoctorId"] = a.DoctorId,
            ["StartTime"] = _d.Dt(a.StartTime),
            ["DurationMinutes"] = a.DurationMinutes,
            ["Status"] = (int)a.Status,
            ["Reason"] = a.Reason,
            ["Notes"] = a.Notes,
            ["Fee"] = a.Fee,
            ["CreatedAt"] = _d.Dt(created)
        }, ct).ConfigureAwait(false);
    }

    public async Task UpdateAppointmentAsync(Appointment a, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var args = new DynamicParameters();
        args.Add("PatientId", a.PatientId);
        args.Add("DoctorId", a.DoctorId);
        args.Add("StartTime", _d.Dt(a.StartTime));
        args.Add("DurationMinutes", a.DurationMinutes);
        args.Add("Status", (int)a.Status);
        args.Add("Reason", a.Reason);
        args.Add("Notes", a.Notes);
        args.Add("Fee", a.Fee);
        args.Add("Id", a.Id);
        await conn.ExecuteAsync(Cmd(
            "UPDATE Appointments SET PatientId=@PatientId, DoctorId=@DoctorId, StartTime=@StartTime, " +
            "DurationMinutes=@DurationMinutes, Status=@Status, Reason=@Reason, Notes=@Notes, Fee=@Fee WHERE Id=@Id",
            args, ct)).ConfigureAwait(false);
    }

    public async Task UpdateAppointmentStatusAsync(int id, AppointmentStatus status, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        await conn.ExecuteAsync(Cmd("UPDATE Appointments SET Status = @st WHERE Id = @id",
            new { st = (int)status, id }, ct)).ConfigureAwait(false);
    }

    public async Task DeleteAppointmentAsync(int id, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        await conn.ExecuteAsync(Cmd("DELETE FROM Appointments WHERE Id = @id", new { id }, ct)).ConfigureAwait(false);
    }

    public async Task<bool> HasConflictAsync(int doctorId, DateTime start, int durationMinutes,
        int? excludeAppointmentId = null, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var end = start.AddMinutes(durationMinutes);
        var sql = "SELECT StartTime, DurationMinutes FROM Appointments " +
                  "WHERE DoctorId = @doctorId AND Status <> @cancelled AND StartTime >= @pFrom AND StartTime < @pTo";
        var p = new DynamicParameters();
        p.Add("doctorId", doctorId);
        p.Add("cancelled", (int)AppointmentStatus.Cancelled);
        p.Add("pFrom", _d.Dt(start.AddDays(-1)));
        p.Add("pTo", _d.Dt(end.AddDays(1)));
        if (excludeAppointmentId.HasValue)
        {
            sql += " AND Id <> @excludeId";
            p.Add("excludeId", excludeAppointmentId.Value);
        }
        var rows = await conn.QueryAsync<SlotRow>(Cmd(sql, p, ct)).ConfigureAwait(false);
        return rows.Any(r => r.StartTime < end && start < r.StartTime.AddMinutes(r.DurationMinutes));
    }

    // ---------- dashboard ----------

    public async Task<DashboardStats> GetDashboardStatsAsync(DateTime today, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct).ConfigureAwait(false);
        var from = today.Date;
        var to = from.AddDays(1);
        var now = DateTime.Now;

        async Task<int> CountAsync(string where, DynamicParameters p) =>
            await conn.ExecuteScalarAsync<int>(Cmd("SELECT COUNT(*) FROM " + where, p, ct)).ConfigureAwait(false);

        DynamicParameters DayParams(AppointmentStatus? st = null)
        {
            var p = new DynamicParameters();
            p.Add("pFrom", _d.Dt(from));
            p.Add("pTo", _d.Dt(to));
            if (st.HasValue) p.Add("st", (int)st.Value);
            return p;
        }

        const string day = "Appointments WHERE StartTime >= @pFrom AND StartTime < @pTo";
        var stats = new DashboardStats
        {
            TodayTotal = await CountAsync(day, DayParams()).ConfigureAwait(false),
            TodayCompleted = await CountAsync(day + " AND Status = @st", DayParams(AppointmentStatus.Completed)).ConfigureAwait(false),
            TodayCancelled = await CountAsync(day + " AND Status = @st", DayParams(AppointmentStatus.Cancelled)).ConfigureAwait(false)
        };

        var up = new DynamicParameters();
        up.Add("pNow", _d.Dt(now));
        up.Add("pEnd", _d.Dt(now.AddDays(7)));
        up.Add("st", (int)AppointmentStatus.Cancelled);
        stats.UpcomingWeek = await CountAsync("Appointments WHERE StartTime >= @pNow AND StartTime < @pEnd AND Status <> @st", up).ConfigureAwait(false);

        stats.TotalPatients = await CountAsync("Patients WHERE 1 = 1", new DynamicParameters()).ConfigureAwait(false);
        stats.ActiveDoctors = await CountAsync("Doctors WHERE IsActive = 1", new DynamicParameters()).ConfigureAwait(false);

        var rev = await conn.ExecuteScalarAsync<decimal?>(Cmd(
            "SELECT SUM(Fee) FROM " + day + " AND Status = @st", DayParams(AppointmentStatus.Completed), ct)).ConfigureAwait(false);
        stats.TodayRevenue = rev ?? 0m;

        stats.TodayAppointments = await QueryAppointmentsAsync(conn, new AppointmentFilter { From = from, To = to }, ct).ConfigureAwait(false);
        return stats;
    }
}
