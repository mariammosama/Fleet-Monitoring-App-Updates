using Microsoft.EntityFrameworkCore;
using version1.Models;

namespace version1.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<TruckIdleReason> TruckIdleReasons { get; set; }
        public DbSet<AppSettings> Settings { get; set; }
        public DbSet<PredefinedReason> PredefinedReasons { get; set; }
        public DbSet<AppUser> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Seed default settings if none exist
            modelBuilder.Entity<AppSettings>().HasData(new AppSettings
            {
                Id = 1,
                MaxIdleMinutes = 30,
                WarningThresholdMinutes = 15,
                RedColorCode = "#ef4444",
                YellowColorCode = "#f59e0b",
                GreenColorCode = "#10b981"
            });
            
            // Seed initial Admin user
            modelBuilder.Entity<AppUser>().HasData(new AppUser
            {
                Username = "MARIAM.OSAMA", // Change this to the actual Windows username if different
                Role = UserRole.Admin
            });
        }
    }
}
