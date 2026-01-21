using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using version1.Services;
using version1.Data;
using version1.Models;
using System.Security.Claims;

namespace version1.Controllers
{
    [Authorize(Roles = "Admin,Supervisor,User")]
    public class TruckIdleController : Controller
    {
        private readonly TruckIdleRepository _repository;
        private readonly AppDbContext _context;
        private readonly DataPreloaderService _preloader;
        public TruckIdleController(TruckIdleRepository repository, AppDbContext context, DataPreloaderService preloader)
        {
            _repository = repository;
            _context = context;
            _preloader = preloader;
        }
        public async Task<IActionResult> Index()
        {
            var username = User.Identity?.Name ?? "";
            var data = await _preloader.GetPreloadedDataAsync(username) ?? await _repository.GetTruckIdleAsync();
            
            var shiftStart = GetCurrentShiftStart();
            var reasons = await _context.TruckIdleReasons
                .Where(r => r.SubmittedAt >= shiftStart)
                .ToListAsync();

            var settings = await _context.Settings.FirstOrDefaultAsync() ?? new AppSettings();
            var predefined = await _context.PredefinedReasons.ToListAsync();

            ViewBag.Reasons = reasons;
            ViewBag.Settings = settings;
            ViewBag.Predefined = predefined;

            return View(data);
        }
        [HttpPost]
        public async Task<IActionResult> SubmitReason(string truckName, string pareto1, string pareto2, string pareto3, DateTime? eventTime, string moveType, DateTime? carryTime)
        {
            var parts = new[] { pareto1, pareto2, pareto3 }.Where(p => !string.IsNullOrEmpty(p)).ToArray();
            var fullReason = string.Join(" - ", parts);

            var newReason = new TruckIdleReason
            {
                TruckName = truckName,
                Reason = fullReason,
                Pareto1 = pareto1 ?? "",
                Pareto2 = pareto2 ?? "",
                Pareto3 = pareto3 ?? "",
                EventTime = eventTime ?? DateTime.Now,
                SubmittedBy = User.Identity?.Name ?? "Unknown",
                SubmittedAt = DateTime.Now,
                MoveType = moveType,
                CarryTime = carryTime
            };

            _context.TruckIdleReasons.Add(newReason);
            await _context.SaveChangesAsync();
            
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer)) return Redirect(referer);
            return RedirectToAction("Index");
        }
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPost]
        public async Task<IActionResult> EditReason(int id, string pareto1, string pareto2, string pareto3)
        {
            var existing = await _context.TruckIdleReasons.FindAsync(id);
            if (existing != null)
            {
                var parts = new[] { pareto1, pareto2, pareto3 }.Where(p => !string.IsNullOrEmpty(p)).ToArray();
                var fullReason = string.Join(" - ", parts);

                existing.Reason = fullReason;
                existing.Pareto1 = pareto1 ?? "";
                existing.Pareto2 = pareto2 ?? "";
                existing.Pareto3 = pareto3 ?? "";
                existing.SubmittedAt = DateTime.Now; // Update time of edit
                existing.SubmittedBy = User.Identity?.Name ?? existing.SubmittedBy;
                _context.TruckIdleReasons.Update(existing);
                await _context.SaveChangesAsync();
            }
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer)) return Redirect(referer);
            return RedirectToAction("Reports");
        }
        [Authorize(Roles = "Supervisor,Admin")]
        [HttpPost]
        public async Task<IActionResult> UpdateSettings(AppSettings settings)
        {
            var existing = await _context.Settings.FirstOrDefaultAsync();
            if (existing != null)
            {
                existing.MaxIdleMinutes = settings.MaxIdleMinutes;
                existing.WarningThresholdMinutes = settings.WarningThresholdMinutes;
                // Preserve colors, as they were removed from the UI
                _context.Settings.Update(existing);
            }
            else
            {
                _context.Settings.Add(settings);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }
        [Authorize(Roles = "User,Supervisor,Admin")]
        public async Task<IActionResult> Reports()
        {
            var reasons = await _context.TruckIdleReasons.ToListAsync();
            ViewBag.Settings = await _context.Settings.FirstOrDefaultAsync() ?? new AppSettings();
            ViewBag.Predefined = await _context.PredefinedReasons.ToListAsync();
            ViewBag.ShiftStart = GetCurrentShiftStart();
            return View(reasons);
        }
        [Authorize(Roles = "User,Supervisor,Admin")]
        public async Task<IActionResult> Statistics(string timeframe = "All", DateTime? startDate = null, DateTime? endDate = null)
        {
            var query = _context.TruckIdleReasons.AsQueryable();

            if (timeframe == "Shift")
            {
                var shiftStart = GetCurrentShiftStart();
                query = query.Where(r => r.SubmittedAt >= shiftStart);
            }
            else if (timeframe == "Today")
            {
                var today = DateTime.Today;
                query = query.Where(r => r.SubmittedAt >= today);
            }
            else if (timeframe == "Weekly")
            {
                var sevenDaysAgo = DateTime.Now.AddDays(-7);
                query = query.Where(r => r.SubmittedAt >= sevenDaysAgo);
            }
            else if (timeframe == "Monthly")
            {
                var thirtyDaysAgo = DateTime.Now.AddDays(-30);
                query = query.Where(r => r.SubmittedAt >= thirtyDaysAgo);
            }
            else if (timeframe == "Custom" && startDate.HasValue)
            {
                var end = endDate.HasValue ? endDate.Value.Date.AddDays(1).AddTicks(-1) : DateTime.Now;
                query = query.Where(r => r.SubmittedAt >= startDate.Value.Date && r.SubmittedAt <= end);
            }

            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            var p1Stats = await query
                .GroupBy(r => r.Pareto1)
                .Select(g => new { Reason = g.Key, Count = g.Count() })
                .Where(x => !string.IsNullOrEmpty(x.Reason))
                .OrderByDescending(x => x.Count)
                .ToListAsync();

            var p2Stats = await query
                .GroupBy(r => r.Pareto2)
                .Select(g => new { Reason = g.Key, Count = g.Count() })
                .Where(x => !string.IsNullOrEmpty(x.Reason))
                .OrderByDescending(x => x.Count)
                .ToListAsync();

            var p3Stats = await query
                .GroupBy(r => r.Pareto3)
                .Select(g => new { Reason = g.Key, Count = g.Count() })
                .Where(x => !string.IsNullOrEmpty(x.Reason))
                .OrderByDescending(x => x.Count)
                .ToListAsync();

            ViewBag.Stats = p1Stats.Select(x => new StatisticItem { Reason = x.Reason, Count = x.Count }).ToList();
            ViewBag.P1Stats = p1Stats.Select(x => new StatisticItem { Reason = x.Reason, Count = x.Count }).ToList();
            ViewBag.P2Stats = p2Stats.Select(x => new StatisticItem { Reason = x.Reason, Count = x.Count }).ToList();
            ViewBag.P3Stats = p3Stats.Select(x => new StatisticItem { Reason = x.Reason, Count = x.Count }).ToList();
            
            // Calculate Duration Intervals
            var allReasons = await query.ToListAsync();
            var intervals = new Dictionary<string, int>
            {
                { "15-30m", 0 },
                { "30-60m", 0 },
                { "60-90m", 0 },
                { "90-120m", 0 },
                { "120m+", 0 }
            };

            foreach (var r in allReasons)
            {
                var duration = (r.SubmittedAt - r.EventTime).TotalMinutes;
                if (duration <= 30) intervals["15-30m"]++;
                else if (duration <= 60) intervals["30-60m"]++;
                else if (duration <= 90) intervals["60-90m"]++;
                else if (duration <= 120) intervals["90-120m"]++;
                else intervals["120m+"]++;
            }

            ViewBag.Intervals = intervals;
            ViewBag.Timeframe = timeframe;
            ViewBag.RawData = allReasons;
            return View();
        }

        public class StatisticItem
        {
            public string Reason { get; set; }
            public int Count { get; set; }
        }
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> ManageReasons()
        {
            var reasons = await _context.PredefinedReasons.ToListAsync();
            return View(reasons);
        }
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPost]
        public async Task<IActionResult> AddPredefinedReason(string pareto1, string pareto2, string pareto3)
        {
            if (!string.IsNullOrWhiteSpace(pareto1))
            {
                _context.PredefinedReasons.Add(new PredefinedReason 
                { 
                    Pareto1 = pareto1,
                    Pareto2 = pareto2,
                    Pareto3 = pareto3
                });
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("ManageReasons");
        }
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPost]
        public async Task<IActionResult> DeletePredefinedReason(int id)
        {
            var reason = await _context.PredefinedReasons.FindAsync(id);
            if (reason != null)
            {
                _context.PredefinedReasons.Remove(reason);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("ManageReasons");
        }
        [Authorize(Roles = "Supervisor,Admin")]
        [HttpPost]
        public async Task<IActionResult> DeleteReason(int id)
        {
            var reason = await _context.TruckIdleReasons.FindAsync(id);
            if (reason != null)
            {
                _context.TruckIdleReasons.Remove(reason);
                await _context.SaveChangesAsync();
            }
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer)) return Redirect(referer);
            return RedirectToAction("Reports");
        }

        private DateTime GetCurrentShiftStart()
        {
            var now = DateTime.Now;
            if (now.Hour >= 7 && now.Hour < 19)
            {
                // Day Shift: 07:00 AM Today
                return now.Date.AddHours(7);
            }
            else
            {
                // Night Shift
                if (now.Hour >= 19)
                {
                    // 07:00 PM Today
                    return now.Date.AddHours(19);
                }
                else
                {
                    // 07:00 PM Yesterday
                    return now.Date.AddDays(-1).AddHours(19);
                }
            }
        }
    }
}
