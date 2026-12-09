using ClinicApp.Config;
using ClinicApp.Models;

namespace ClinicApp.Data;

/*
 * CONTRACT shared between the data layer and the UI.
 *
 * Implemented in ClinicApp.Data (data layer):
 *   - static class SettingsStore   (Config/SettingsStore.cs)
 *       static string SettingsPath { get; }
 *       static AppSettings Load();                 // creates default SQLite profile if none
 *       static void Save(AppSettings s);
 *       static string GetPassword(ConnectionProfile p);
 *       static void SetPassword(ConnectionProfile p, string plain);
 *       static string DefaultSqlitePath { get; }
 *   - static class ConnectionStringBuilder         (Data/ConnectionStringBuilder.cs)
 *       static string Build(ConnectionProfile p);  // honors CustomConnectionString
 *       static int DefaultPort(DatabaseType t);
 *   - class ClinicDataService : IClinicDataService (Data/ClinicDataService.cs)
 *       ctor ClinicDataService(ConnectionProfile profile)
 *
 * The UI talks ONLY to IClinicDataService + SettingsStore + ConnectionStringBuilder.
 */
public interface IClinicDataService
{
    ConnectionProfile Profile { get; }

    Task<ConnectionTestResult> TestConnectionAsync(CancellationToken ct = default);
    /// <summary>Create tables/indexes if missing (idempotent). Safe to call at every start.</summary>
    Task EnsureSchemaAsync(CancellationToken ct = default);
    /// <summary>Insert a couple of sample doctors if the Doctors table is empty.</summary>
    Task SeedSampleDataAsync(CancellationToken ct = default);

    // Patients
    Task<List<Patient>> GetPatientsAsync(string? search = null, CancellationToken ct = default);
    Task<Patient?> GetPatientAsync(int id, CancellationToken ct = default);
    Task<int> AddPatientAsync(Patient p, CancellationToken ct = default);   // returns new Id
    Task UpdatePatientAsync(Patient p, CancellationToken ct = default);
    /// <summary>Throws InvalidOperationException (Arabic message) if patient has appointments.</summary>
    Task DeletePatientAsync(int id, CancellationToken ct = default);

    // Doctors
    Task<List<Doctor>> GetDoctorsAsync(bool activeOnly = false, CancellationToken ct = default);
    Task<int> AddDoctorAsync(Doctor d, CancellationToken ct = default);
    Task UpdateDoctorAsync(Doctor d, CancellationToken ct = default);
    /// <summary>Throws InvalidOperationException (Arabic message) if doctor has appointments.</summary>
    Task DeleteDoctorAsync(int id, CancellationToken ct = default);

    // Appointments (lists include PatientName, PatientPhone, DoctorName, ordered by StartTime)
    Task<List<Appointment>> GetAppointmentsAsync(AppointmentFilter filter, CancellationToken ct = default);
    Task<int> AddAppointmentAsync(Appointment a, CancellationToken ct = default);
    Task UpdateAppointmentAsync(Appointment a, CancellationToken ct = default);
    Task UpdateAppointmentStatusAsync(int id, AppointmentStatus status, CancellationToken ct = default);
    Task DeleteAppointmentAsync(int id, CancellationToken ct = default);
    /// <summary>True if the doctor has another non-cancelled appointment overlapping [start, start+duration).</summary>
    Task<bool> HasConflictAsync(int doctorId, DateTime start, int durationMinutes, int? excludeAppointmentId = null, CancellationToken ct = default);

    Task<DashboardStats> GetDashboardStatsAsync(DateTime today, CancellationToken ct = default);
}
