using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using version1.Data;
using version1.Models;

namespace version1.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _context.Users.ToListAsync();
            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> AddUser(string username, UserRole role)
        {
            if (string.IsNullOrEmpty(username)) return RedirectToAction(nameof(Index));

            var existingUser = await _context.Users.FindAsync(username.ToUpper());
            if (existingUser != null)
            {
                existingUser.Role = role;
            }
            else
            {
                _context.Users.Add(new AppUser { Username = username.ToUpper(), Role = role });
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string username)
        {
            var user = await _context.Users.FindAsync(username);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        } 
    }
}
