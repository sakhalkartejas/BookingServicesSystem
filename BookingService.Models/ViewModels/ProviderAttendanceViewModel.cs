using System;

namespace BookingService.Models.ViewModels
{
    public class ProviderAttendanceViewModel
    {
    public int ProviderId { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;

    public string? ProfileImage { get; set; }

    public decimal? Rating { get; set; }

    public bool IsAvailable { get; set; }

    public int TotalBookings { get; set; }

    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public int AttendancePercentage { get; set; }

    public DateTime? LastActiveTime { get; set; }

    // 🔥 NEW: DAILY ATTENDANCE SUPPORT
    public DateOnly TodayDate { get; set; }
    public bool HasCheckedInToday { get; set; }
    public bool HasCheckedOutToday { get; set; }

    public DateTime? TodayCheckIn { get; set; }
    public DateTime? TodayCheckOut { get; set; }

    public string TodayStatus { get; set; } = "Not Marked";
    }
}
