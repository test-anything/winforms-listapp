namespace ClinicApp.Models;

public enum Gender { Male = 0, Female = 1 }

public enum AppointmentStatus
{
    Scheduled = 0,   // مجدول
    Confirmed = 1,   // مؤكد
    Completed = 2,   // مكتمل
    Cancelled = 3,   // ملغي
    NoShow = 4       // لم يحضر
}

public class Patient
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public Gender Gender { get; set; }
    public DateTime? BirthDate { get; set; }
    public string? NationalId { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public override string ToString() => FullName;
}

public class Doctor
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Specialty { get; set; }
    public string? Phone { get; set; }
    public decimal ConsultationFee { get; set; }
    public bool IsActive { get; set; } = true;
    public override string ToString() => string.IsNullOrWhiteSpace(Specialty) ? FullName : $"{FullName} — {Specialty}";
}

public class Appointment
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public DateTime StartTime { get; set; }
    public int DurationMinutes { get; set; } = 30;
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public decimal Fee { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Read-only, filled by joins when listing
    public string PatientName { get; set; } = "";
    public string? PatientPhone { get; set; }
    public string DoctorName { get; set; } = "";
    public DateTime EndTime => StartTime.AddMinutes(DurationMinutes);
}

public class AppointmentFilter
{
    public DateTime? From { get; set; }          // inclusive (StartTime >= From)
    public DateTime? To { get; set; }            // exclusive (StartTime < To)
    public int? DoctorId { get; set; }
    public int? PatientId { get; set; }
    public AppointmentStatus? Status { get; set; }
    public string? Search { get; set; }          // matches patient name / phone / reason
}

public class DashboardStats
{
    public int TodayTotal { get; set; }
    public int TodayCompleted { get; set; }
    public int TodayCancelled { get; set; }
    public int UpcomingWeek { get; set; }
    public int TotalPatients { get; set; }
    public int ActiveDoctors { get; set; }
    public decimal TodayRevenue { get; set; }    // sum of Fee for Completed today
    public List<Appointment> TodayAppointments { get; set; } = new();
}
