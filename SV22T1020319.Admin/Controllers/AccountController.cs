using SV22T1020319.Admin;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Security;
using System.Threading.Tasks;

namespace SV22T1020319.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý tài khoản người dùng (đăng nhập, đăng xuất, đổi mật khẩu).
    /// </summary>
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Hiển thị trang đăng nhập hệ thống.
        /// </summary>
        /// <returns>View trang đăng nhập.</returns>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(username))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin đăng nhập");
                return View();
            }
            // Ma hoa mD5 password
            string hashedPassword = CryptHelper.HashMD5(password);
            
            var userAccount = await SecurityDataService.AuthenticateUserAsync(username, hashedPassword);

            if (userAccount == null)
            {
                ModelState.AddModelError("", "Thông tin đăng nhập không hợp lệ");
                return View();
            }
            //xư lý đăng nhập thành công, lưu thông tin tài khoản vào session hoặc cookie
            var roles = (userAccount.RoleNames ?? string.Empty)
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(m => m.Trim())
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .ToList();

            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = roles
            };
            //2. tạo đối tượng ClaimsPrincipal từ thông tin tài khoản
            var principal = userData.CreatePrincipal();
            //3. cấp giấy chứng nhận đăng nhập (cookie) cho người dùng(ghi nhân phiên đăng nhập)
            await HttpContext.SignInAsync(principal);
            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Xử lý đăng xuất và chuyển hướng về trang đăng nhập.
        /// </summary>
        /// <returns>Chuyển hướng đến action Login.</returns>
        public async Task<IActionResult> Logout()

        {
            //Xử lý đăng xuất, xóa thông tin đăng nhập trong session hoặc cookie
            HttpContext.Session.Clear(); // Xóa dữ liệu trong session
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        /// <summary>
        /// Hiển thị trang đổi mật khẩu cho người dùng hiện tại.
        /// </summary>
        /// <returns>View trang đổi mật khẩu.</returns>
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrEmpty(oldPassword) || string.IsNullOrEmpty(newPassword) || string.IsNullOrEmpty(confirmPassword))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("", "Mật khẩu mới không trùng khớp");
                return View();
            }

            var userName = User.GetUserData()?.UserName;
            if (string.IsNullOrEmpty(userName)) return RedirectToAction("Login");
            
            var hashedPassword = CryptHelper.HashMD5(oldPassword);
            var userAccount = await SecurityDataService.AuthenticateUserAsync(userName, hashedPassword);
            if (userAccount == null)
            {
                ModelState.AddModelError("", "Mật khẩu cũ không chính xác");
                return View();
            }

            var newHashedPassword = CryptHelper.HashMD5(newPassword);
            var result = await SecurityDataService.ChangeUserPasswordAsync(userName, newHashedPassword);
            if (result)
            {
                TempData["SuccessMessage"] = "Đổi mật khẩu thành công";
                return RedirectToAction("ChangePassword");
            }

            ModelState.AddModelError("", "Đổi mật khẩu thất bại");
            return View();
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            
            return View();
        }
    }
}
