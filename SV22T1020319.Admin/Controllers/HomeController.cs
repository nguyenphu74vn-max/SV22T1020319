using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020319.Admin.Models;

namespace SV22T1020319.Admin.Controllers
{
    /// <summary>
    /// Controller trang chủ của khu vực Admin, xử lý trang chính, chính sách bảo mật và lỗi ứng dụng.
    /// </summary>
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Hiển thị trang chủ của khu vực quản trị (Dashboard).
        /// </summary>
        /// <returns>View trang chủ Admin.</returns>
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Hiển thị trang chính sách bảo mật.
        /// </summary>
        /// <returns>View trang chính sách bảo mật.</returns>
        public IActionResult Privacy()
        {
            return View();
        }

        /// <summary>
        /// Hiển thị trang thông báo lỗi khi có ngoại lệ xảy ra trong ứng dụng.
        /// Không lưu cache để đảm bảo thông tin lỗi luôn được cập nhật mới nhất.
        /// </summary>
        /// <returns>View lỗi kèm thông tin RequestId để tra cứu.</returns>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

