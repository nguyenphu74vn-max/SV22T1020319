using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Common;
using SV22T1020319.Models.Partner;

namespace SV22T1020319.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý khách hàng (danh sách, thêm, sửa, xóa, đổi mật khẩu).
    /// </summary>
    [Authorize]
    public class CustomerController : Controller
    {
        private const string CUSTOMER_SEARCH = "CustomerSearchInput";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CUSTOMER_SEARCH);
            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }
            return View(input);
        }

        [HttpGet]
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var results = await PartnerDataService.ListCustomersAsync(input);
            ApplicationContext.SetSessionData(CUSTOMER_SEARCH, input);
            return View(results);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Thêm khách hàng";
            return View("Edit", new Customer()
            {
                CustomerID = 0,
                IsLocked = false,
                Province = ""
            });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var customer = await PartnerDataService.GetCustomerAsync(id);
            if (customer == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật khách hàng";
            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Customer data, string password = "", string confirmPassword = "")
        {
            ViewBag.Title = data.CustomerID == 0 ? "Thêm khách hàng" : "Cập nhật khách hàng";

            try
            {
                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Tên khách hàng không được để trống");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Email không được để trống");
                else if (!await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, data.CustomerID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã tồn tại");

                if (string.IsNullOrWhiteSpace(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Tỉnh / thành không được để trống");

                if (data.CustomerID == 0)
                {
                    if (string.IsNullOrWhiteSpace(password))
                        ModelState.AddModelError("password", "Mật khẩu không được để trống");

                    if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
                        ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");
                }

                if (!ModelState.IsValid)
                    return View("Edit", data);

                if (string.IsNullOrWhiteSpace(data.ContactName)) data.ContactName = data.CustomerName;
                if (string.IsNullOrWhiteSpace(data.Phone)) data.Phone = string.Empty;
                if (string.IsNullOrWhiteSpace(data.Address)) data.Address = string.Empty;
                if (string.IsNullOrWhiteSpace(data.Province)) data.Province = string.Empty;

                if (data.CustomerID == 0)
                {
                    string hashedPassword = CryptHelper.HashMD5(password);
                    await PartnerDataService.AddCustomerAsync(data, hashedPassword);
                }
                else
                {
                    await PartnerDataService.UpdateCustomerAsync(data);
                }

                TempData["SuccessMessage"] = data.CustomerID == 0
                    ? "Đã thêm khách hàng thành công."
                    : "Đã cập nhật khách hàng thành công.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Lỗi khi lưu dữ liệu: {ex.Message}");
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var customer = await PartnerDataService.GetCustomerAsync(id);
            if (customer == null)
                return RedirectToAction("Index");

            bool canDelete = !await PartnerDataService.IsUsedCustomerAsync(id);
            ViewBag.CanDelete = canDelete;

            if (HttpMethods.IsPost(Request.Method))
            {
                if (!canDelete)
                {
                    ModelState.AddModelError(string.Empty, "Khách hàng này đang được sử dụng trong đơn hàng nên không thể xóa.");
                    return View(customer);
                }

                bool result = await PartnerDataService.DeleteCustomerAsync(id);
                TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                    ? "Đã xóa khách hàng thành công."
                    : "Xóa khách hàng không thành công.";

                return RedirectToAction("Index");
            }

            return View(customer);
        }

        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            ViewBag.Title = "Đổi mật khẩu khách hàng";
            var customer = await PartnerDataService.GetCustomerAsync(id);
            if (customer == null)
                return RedirectToAction("Index");

            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(int customerID, string password = "", string confirmPassword = "")
        {
            ViewBag.Title = "Đổi mật khẩu khách hàng";
            var customer = await PartnerDataService.GetCustomerAsync(customerID);
            if (customer == null)
                return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(password))
                ModelState.AddModelError("password", "Mật khẩu mới không được để trống");

            if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
                return View(customer);

            try
            {
                string hashedPassword = CryptHelper.HashMD5(password);
                bool result = await PartnerDataService.ChangeCustomerPasswordAsync(customerID, hashedPassword);
                if (!result)
                {
                    ModelState.AddModelError(string.Empty, "Đổi mật khẩu thất bại.");
                    return View(customer);
                }

                TempData["SuccessMessage"] = "Đã cập nhật mật khẩu khách hàng thành công.";
                return RedirectToAction("Edit", new { id = customerID });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Đổi mật khẩu thất bại: {ex.Message}");
                return View(customer);
            }
        }
    }
}
