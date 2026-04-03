using Microsoft.AspNetCore.Mvc;
using PeShop.Dtos.Requests;
using PeShop.Interfaces;
using PeShop.Constants;
using PeShop.Services;

namespace PeShop.MVC.Controllers
{
    [Route("manage")]
    public class LoginController : Controller
    {
        private readonly IJwtHelper _jwtHelper;
        private readonly IAuthService _authService;

        public LoginController(IJwtHelper jwtHelper, IAuthService authService)
        {
            _jwtHelper = jwtHelper;
            _authService = authService;
        }

        [HttpGet("login")]
        public IActionResult Index()
        {
            // Nếu đã đăng nhập và có role Admin, redirect đến GHN Tool
            var token = HttpContext.Session.GetString("AccessToken");
            if (!string.IsNullOrEmpty(token))
            {
                var roles = _jwtHelper.GetRolesFromToken(token);
                if (roles.Contains(RoleConstants.Admin))
                {
                    return RedirectToAction("SwitchStatus", "GHNTool");
                }
            }

            return View();
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromForm] LoginRequest request)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                ViewBag.Error = errors.Any() ? string.Join(", ", errors) : "Vui lòng nhập đầy đủ thông tin";
                return View("Index", request);
            }

            try
            {
                // Gọi trực tiếp AuthService thay vì gọi qua HTTP
                var loginResponse = await _authService.LoginAsync(request);

                if (loginResponse != null)
                {
                    var token = loginResponse.AccessToken;

                    // Kiểm tra token hợp lệ
                    if (string.IsNullOrEmpty(token) || !_jwtHelper.IsTokenValid(token))
                    {
                        Console.WriteLine($"[DEBUG] Token validation failed");
                        ViewBag.Error = "Token không hợp lệ. Vui lòng thử lại.";
                        return View("Index", request);
                    }

                    // Kiểm tra role Admin trong token
                    var roles = _jwtHelper.GetRolesFromToken(token);
                    if (!roles.Contains(RoleConstants.Admin))
                    {
                        ViewBag.Error = "Bạn không có quyền truy cập. Chỉ Admin mới được phép đăng nhập.";
                        return View("Index", request);
                    }

                    // Lưu token vào session
                    HttpContext.Session.SetString("AccessToken", token);

                    // Redirect đến GHN Tool
                    return RedirectToAction("SwitchStatus", "GHNTool");
                }
                else
                {
                    ViewBag.Error = "Đăng nhập thất bại. Vui lòng kiểm tra lại thông tin đăng nhập.";
                    return View("Index", request);
                }
            }
            catch (PeShop.Exceptions.BadRequestException ex)
            {
                ViewBag.Error = ex.Message;
                return View("Index", request);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Login Error] {ex.Message}");
                ViewBag.Error = "Đăng nhập thất bại. Vui lòng kiểm tra lại thông tin đăng nhập.";
                return View("Index", request);
            }
        }

        [HttpGet("login/logout")]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }
    }
}

