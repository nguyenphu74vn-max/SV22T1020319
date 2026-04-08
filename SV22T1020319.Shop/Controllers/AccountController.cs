using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Partner;
using SV22T1020319.Models.Security;
using SV22T1020319.Shop.Models.Account;

namespace SV22T1020319.Shop.Controllers
{
    public class AccountController : Controller
    {
        private readonly ILogger<AccountController> _logger;

        public AccountController(ILogger<AccountController> logger)
        {
            _logger = logger;
        }

        [AllowAnonymous]
        public IActionResult Login(string returnUrl = "")
        {
            if (User.Identity?.IsAuthenticated ?? false)
                return RedirectToAction("Index", "Home");

            return View(new LoginViewModel() { ReturnUrl = returnUrl });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                string userName = model.UserName.Trim().ToLower();
                string hashedPassword = CryptHelper.HashMD5(model.Password);
                UserAccount? userAccount = await SecurityDataService.AuthenticateAsync(userName, hashedPassword);

                if (userAccount == null)
                {
                    ModelState.AddModelError(string.Empty, "Thông tin đăng nhập không hợp lệ, hoặc tài khoản đang bị khóa.");
                    return View(model);
                }

                await SignInAsync(userAccount);

                if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    return Redirect(model.ReturnUrl);

                TempData["SuccessMessage"] = "Đăng nhập thành công.";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi dang nhap customer voi email {Email}", model.UserName);
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận. Vui lòng thử đăng nhập lại sau ít phút.");
                return View(model);
            }
        }

        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated ?? false)
                return RedirectToAction("Index", "Home");

            return View(new RegisterViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                string email = model.Email.Trim().ToLower();
                if (!await PartnerDataService.ValidatelCustomerEmailAsync(email))
                {
                    ModelState.AddModelError(nameof(model.Email), "Email đã tồn tại trong hệ thống.");
                    return View(model);
                }

                int customerId = await SecurityDataService.RegisterCustomerAccountAsync(new Customer()
                {
                    CustomerName = model.CustomerName,
                    ContactName = model.ContactName,
                    Province = model.Province,
                    Address = model.Address,
                    Phone = model.Phone,
                    Email = email,
                    IsLocked = false
                }, CryptHelper.HashMD5(model.Password));

                if (customerId <= 0)
                {
                    ModelState.AddModelError(string.Empty, "Không thể đăng ký tài khoản. Vui lòng kiểm tra lại thông tin và thử lại.");
                    return View(model);
                }

                var userAccount = await SecurityDataService.AuthenticateAsync(email, CryptHelper.HashMD5(model.Password));
                if (userAccount != null)
                    await SignInAsync(userAccount);

                TempData["SuccessMessage"] = "Đăng ký tài khoản thành công.";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi dang ky customer voi email {Email}", model.Email);
                ModelState.AddModelError(string.Empty, "Không thể tạo tài khoản lúc này. Vui lòng thử lại sau.");
                return View(model);
            }
        }

        [Authorize(Roles = WebUserRoles.Customer)]
        public async Task<IActionResult> Profile()
        {
            try
            {
                var customer = await GetCurrentCustomerAsync();
                if (customer == null)
                    return RedirectToAction("Login");

                return View(new ProfileViewModel()
                {
                    CustomerID = customer.CustomerID,
                    CustomerName = customer.CustomerName,
                    ContactName = customer.ContactName,
                    Province = customer.Province ?? string.Empty,
                    Address = customer.Address ?? string.Empty,
                    Phone = customer.Phone ?? string.Empty,
                    Email = customer.Email
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi tai thong tin ca nhan customer {CustomerId}", User.GetCustomerId());
                TempData["ErrorMessage"] = "Không thể tải thông tin cá nhân lúc này.";
                return RedirectToAction("Index", "Home");
            }
        }

        [Authorize(Roles = WebUserRoles.Customer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var customer = await GetCurrentCustomerAsync();
                if (customer == null)
                    return RedirectToAction("Login");

                string newEmail = model.Email.Trim().ToLower();
                if (!customer.Email.Trim().Equals(newEmail, StringComparison.OrdinalIgnoreCase)
                    && !await PartnerDataService.ValidatelCustomerEmailAsync(newEmail, customer.CustomerID))
                {
                    ModelState.AddModelError(nameof(model.Email), "Email đã tồn tại trong hệ thống.");
                    return View(model);
                }

                customer.CustomerName = model.CustomerName.Trim();
                customer.ContactName = model.ContactName.Trim();
                customer.Province = NormalizeOptional(model.Province);
                customer.Address = NormalizeOptional(model.Address);
                customer.Phone = NormalizeOptional(model.Phone);
                customer.Email = newEmail;

                bool updatedCustomer = await PartnerDataService.UpdateCustomerAsync(customer);
                if (!updatedCustomer)
                {
                    ModelState.AddModelError(string.Empty, "Không thể cập nhật thông tin cá nhân.");
                    return View(model);
                }

                await SignInAsync(SecurityDataService.CreateCustomerUserAccount(customer));

                TempData["SuccessMessage"] = "Cập nhật thông tin cá nhân thành công.";
                return RedirectToAction(nameof(Profile));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi cap nhat profile customer {CustomerId}", User.GetCustomerId());
                ModelState.AddModelError(string.Empty, "Không thể lưu thay đổi lúc này. Vui lòng thử lại sau.");
                return View(model);
            }
        }

        [Authorize(Roles = WebUserRoles.Customer)]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [Authorize(Roles = WebUserRoles.Customer)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var userData = User.GetUserData();
                if (userData == null)
                    return RedirectToAction("Login");

                string userName = userData.UserName?.Trim().ToLower() ?? string.Empty;
                var account = await SecurityDataService.AuthenticateAsync(userName, CryptHelper.HashMD5(model.OldPassword));
                if (account == null)
                {
                    ModelState.AddModelError(nameof(model.OldPassword), "Mật khẩu hiện tại không đúng.");
                    return View(model);
                }

                bool result = await SecurityDataService.ChangePasswordAsync(userName, CryptHelper.HashMD5(model.NewPassword));
                if (!result)
                {
                    ModelState.AddModelError(string.Empty, "Không thể đổi mật khẩu.");
                    return View(model);
                }

                TempData["SuccessMessage"] = "Đổi mật khẩu thành công.";
                return RedirectToAction(nameof(Profile));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi doi mat khau customer {CustomerId}", User.GetCustomerId());
                ModelState.AddModelError(string.Empty, "Không thể đổi mật khẩu lúc này. Vui lòng thử lại sau.");
                return View(model);
            }
        }

        [Authorize(Roles = WebUserRoles.Customer)]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private async Task<Customer?> GetCurrentCustomerAsync()
        {
            int customerId = User.GetCustomerId();
            if (customerId <= 0)
                return null;

            return await PartnerDataService.GetCustomerAsync(customerId);
        }

        private static string? NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private async Task SignInAsync(UserAccount userAccount)
        {
            var roles = (userAccount.RoleNames ?? string.Empty)
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(m => m.Trim())
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .ToList();

            var principal = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = roles
            }.CreatePrincipal();

            await HttpContext.SignOutAsync();
            await HttpContext.SignInAsync(principal);
        }
    }
}
