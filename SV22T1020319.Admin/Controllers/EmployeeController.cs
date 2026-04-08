using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Common;
using SV22T1020319.Models.HR;

namespace SV22T1020319.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý nhân viên (danh sách, thêm, sửa, xóa, đổi mật khẩu).
    /// </summary>
    [Authorize]
    public class EmployeeController : Controller
    {
        private const string EMPLOYEE_SEARCH = "EmployeeSearchInput"; // Khóa lưu trữ thông tin tìm kiếm trong session
        private readonly ILogger<EmployeeController> _logger;

        public EmployeeController(ILogger<EmployeeController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// nhập đầu vào tìm kiếm  -> hiển thị kết quả tìm kiếm
        /// Hiển thị danh sách tất cả khách hàng.
        /// </summary>
        /// <returns>View danh sách khách hàng.</returns>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(EMPLOYEE_SEARCH);
            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            return View(input);
        }
        /// <summary>
        /// tìm kiếm trả về kết quả tìm kiếm
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var results = await HRDataService.ListEmployeesAsync(input);
            ApplicationContext.SetSessionData(EMPLOYEE_SEARCH, input);
            return View(results);
        }

        /// <summary>
        /// Hiển thị form thêm nhân viên mới (dùng lại view Edit).
        /// </summary>
        /// <returns>View Edit với tiêu đề "Thêm nhân viên".</returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật thông tin nhân viên";

                //Kiểm tra dữ liệu đầu vào: FullName và Email là bắt buộc, Email chưa được sử dụng bởi nhân viên khác
                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ tên nhân viên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email nhân viên");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng bởi nhân viên khác");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                //Xử lý upload ảnh
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.GetSharedImageFolderPath("employees"), fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                //Tiền xử lý dữ liệu trước khi lưu vào database
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";

                //Lưu dữ liệu vào database (bổ sung hoặc cập nhật)
                if (data.EmployeeID == 0)
                {
                    await HRDataService.AddEmployeeAsync(data);
                }
                else
                {
                    await HRDataService.UpdateEmployeeAsync(data);
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "EmployeeController.SaveData failed. EmployeeID: {EmployeeID}. Message: {Message}. StackTrace: {StackTrace}",
                    data.EmployeeID,
                    ex.Message,
                    ex.StackTrace);

                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng kiểm tra dữ liệu hoặc thử lại sau");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Hiển thị trang xác nhận xóa nhân viên theo ID.
        /// </summary>
        /// <param name="id">ID của nhân viên cần xóa.</param>
        /// <returns>View xác nhận xóa.</returns>
        public async Task<IActionResult> Delete(int id)
        {
            //POST: thực hiện xóa nhân viên nếu có xác nhận
            if (Request.Method == "POST")
            {
                await HRDataService.DeleteEmployeeAsync(id);
                return RedirectToAction("Index");
            }
            //GET: lấy thông tin nhân viên để hiển thị trên trang xác nhận xóa
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null) return RedirectToAction("Index");
            ViewBag.CanDelete = !await HRDataService.IsUsedEmployeeAsync(id);
            return View(model);
        }

        /// <summary>
        /// Hiển thị form đổi mật khẩu cho nhân viên theo ID.
        /// </summary>
        /// <param name="id">ID của nhân viên cần đổi mật khẩu.</param>
        /// <returns>View đổi mật khẩu với tiêu đề "Đổi mật khẩu nhân viên".</returns>
        public async Task<IActionResult> ChangePassword(int id)
        {
            ViewBag.Title = "Đổi mật khẩu nhân viên";
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null)
                return RedirectToAction("Index");
            ViewBag.Employee = employee;
            return View();
        }

        /// <summary>
        /// Hiển thị form phân quyền cho nhân viên.
        /// </summary>
        public async Task<IActionResult> ChangeRole(int id)
        {
            ViewBag.Title = "Phân quyền cho nhân viên";
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null)
                return RedirectToAction("Index");

            var roleNames = await HRDataService.GetEmployeeRoleNamesAsync(id);
            ViewBag.Employee = employee;
            ViewBag.CurrentRoles = roleNames?.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries).ToList() ?? new List<string>();

            return View(employee);
        }

        /// <summary>
        /// Lưu phân quyền cho nhân viên.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ChangeRole(int id, string[] roleNames)
        {
            string roles = string.Join(";", roleNames ?? new string[0]);
            await HRDataService.UpdateEmployeeRoleNamesAsync(id, roles);
            return RedirectToAction("Index");
        }
    }
}
