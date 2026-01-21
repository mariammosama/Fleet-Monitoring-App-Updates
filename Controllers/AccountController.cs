using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using version1.Services;

namespace version1.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly DataPreloaderService _preloader;

        public AccountController(DataPreloaderService preloader)
        {
            _preloader = preloader;
        }

        [Authorize]
        [HttpGet]
        public IActionResult SplashScreen()
        {
            // Clear any existing role selection
            Response.Cookies.Delete("SelectedRole");
            return View();
        }

        [HttpGet]
        public IActionResult GetSystemStatus()
        {
            var status = _preloader.GetGlobalStatus();
            return Json(status);
        }

        [HttpPost]
        [AllowAnonymous]
        public IActionResult SetRole(string role)
        {
            Console.WriteLine($"SetRole called with role: {role}");
            var options = new CookieOptions
            {
                Expires = DateTime.Now.AddDays(7),
                HttpOnly = false, // Changed to false so JavaScript can read it for debugging
                Secure = false, // Allow HTTP in development
                SameSite = SameSiteMode.Lax,
                Path = "/" // Make cookie available to the entire application
            };
            Response.Cookies.Append("SelectedRole", role, options);
            Console.WriteLine($"Cookie set: SelectedRole = {role}");
            return Json(new { success = true, role = role });
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
