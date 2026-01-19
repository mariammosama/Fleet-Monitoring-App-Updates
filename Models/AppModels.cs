using System.ComponentModel.DataAnnotations;

namespace version1.Models
{
    public enum UserRole
    {
        User,
        Supervisor,
        Admin
    }

    public class AppUser
    {
        [Key]
        public string Username { get; set; } = string.Empty;
        public UserRole Role { get; set; }
    }

    public class TruckIdleReason
    {
        [Key]
        public int Id { get; set; }
        public string TruckName { get; set; } = string.Empty;
        public DateTime EventTime { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Pareto1 { get; set; } = string.Empty;
        public string Pareto2 { get; set; } = string.Empty;
        public string Pareto3 { get; set; } = string.Empty;
        public string SubmittedBy { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; } = DateTime.Now;
        public string MoveType { get; set; } = string.Empty; // Laden or Unladen
        public DateTime? CarryTime { get; set; } // T_DRP or T_CLL
    }

    public class AppSettings
    {
        [Key]
        public int Id { get; set; }
        public int MaxIdleMinutes { get; set; } = 30;
        public int WarningThresholdMinutes { get; set; } = 15;
        public string RedColorCode { get; set; } = "#ef4444";
        public string YellowColorCode { get; set; } = "#f59e0b";
        public string GreenColorCode { get; set; } = "#10b981";
    }

    public class PredefinedReason
    {
        public int Id { get; set; }
        public string Pareto1 { get; set; } = "";
        public string Pareto2 { get; set; } = "";
        public string Pareto3 { get; set; } = "";
    }
}
