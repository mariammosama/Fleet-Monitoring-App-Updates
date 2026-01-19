namespace version1.Models
{
    public class TruckIdle
    {
        public string? Truck { get; set; }
        public string? CHE_NAME { get; set; }

        public string? MOVE_KIND { get; set; }
        public string? MOVE_KIND2 { get; set; }

        public string? From_Pos { get; set; }
        public string? POW { get; set; }

        public DateTime? LAST_LGON { get; set; }
        public DateTime? T_COM { get; set; }
        public DateTime? T_DRP { get; set; }
        public DateTime ? T_CLL { get; set; }
        public string? LOC_SLOT { get; set; }
        public string? UNLADEN_LOC_SLOT { get; set; }
        public string? UserId { get; set; }
        public string? LADEN_LOC_SLOT { get; set; }
        public string? CH { get; set; }
    }
}

