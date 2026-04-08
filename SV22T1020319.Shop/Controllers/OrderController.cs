using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Sales;
using SV22T1020319.Shop.Models.Order;

namespace SV22T1020319.Shop.Controllers
{
    [Authorize(Roles = WebUserRoles.Customer)]
    public class OrderController : Controller
    {
        private readonly ILogger<OrderController> _logger;

        public OrderController(ILogger<OrderController> logger)
        {
            _logger = logger;
        }

        public async Task<IActionResult> Checkout()
        {
            try
            {
                var cart = ShoppingCartService.GetShoppingCart();
                if (!cart.Any())
                {
                    TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống.";
                    return RedirectToAction("Index", "Cart");
                }

                var customer = await PartnerDataService.GetCustomerAsync(User.GetCustomerId());
                if (customer == null)
                    return RedirectToAction("Login", "Account");

                return View(new CheckoutViewModel()
                {
                    DeliveryProvince = customer.Province ?? string.Empty,
                    DeliveryAddress = customer.Address ?? string.Empty,
                    Items = cart
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi tai trang checkout cho customer {CustomerId}", User.GetCustomerId());
                TempData["ErrorMessage"] = "Không thể tải trang đặt mua lúc này.";
                return RedirectToAction("Index", "Cart");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (!cart.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống.";
                return RedirectToAction("Index", "Cart");
            }

            model.Items = cart;
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                int customerId = User.GetCustomerId();
                int orderId = await SalesDataService.AddOrderAsync(customerId, model.DeliveryAddress.Trim(), model.DeliveryProvince.Trim());
                if (orderId <= 0)
                {
                    ModelState.AddModelError(string.Empty, "Không thể tạo đơn hàng.");
                    return View(model);
                }

                foreach (var item in cart)
                {
                    bool addDetailResult = await SalesDataService.AddDetailAsync(new OrderDetail()
                    {
                        OrderID = orderId,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.SalePrice
                    });

                    if (!addDetailResult)
                    {
                        ModelState.AddModelError(string.Empty, "Có lỗi xảy ra khi lưu chi tiết đơn hàng.");
                        return View(model);
                    }
                }

                ShoppingCartService.ClearCart();
                TempData["SuccessMessage"] = $"Đặt hàng thành công. Mã đơn hàng của bạn là #{orderId}.";
                return RedirectToAction(nameof(Detail), new { id = orderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi dat hang cho customer {CustomerId}", User.GetCustomerId());
                ModelState.AddModelError(string.Empty, "Không thể đặt hàng lúc này. Vui lòng thử lại sau.");
                return View(model);
            }
        }

        public async Task<IActionResult> History(int page = 1)
        {
            try
            {
                var input = new OrderSearchInput()
                {
                    Page = page <= 0 ? 1 : page,
                    PageSize = ApplicationContext.PageSize > 0 ? ApplicationContext.PageSize : 10,
                    SearchValue = string.Empty,
                    Status = (OrderStatusEnum)0
                };

                var result = await SalesDataService.ListOrdersByCustomerAsync(User.GetCustomerId(), input);
                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi tai lich su don hang cho customer {CustomerId}", User.GetCustomerId());
                TempData["ErrorMessage"] = "Không thể tải lịch sử đơn hàng lúc này.";
                return View(new SV22T1020319.Models.Common.PagedResult<OrderSearchInfo>()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize > 0 ? ApplicationContext.PageSize : 10,
                    RowCount = 0,
                    DataItems = new List<OrderSearchInfo>()
                });
            }
        }

        public async Task<IActionResult> Detail(int id)
        {
            try
            {
                int customerId = User.GetCustomerId();
                var order = await SalesDataService.GetOrderByCustomerAsync(customerId, id);
                if (order == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy đơn hàng.";
                    return RedirectToAction(nameof(History));
                }

                ViewBag.Details = await SalesDataService.ListDetailsAsync(id);
                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi tai chi tiet don hang {OrderId} cho customer {CustomerId}", id, User.GetCustomerId());
                TempData["ErrorMessage"] = "Không thể tải chi tiết đơn hàng lúc này.";
                return RedirectToAction(nameof(History));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string returnUrl = "")
        {
            try
            {
                int customerId = User.GetCustomerId();
                var order = await SalesDataService.GetOrderByCustomerAsync(customerId, id);
                if (order == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy đơn hàng cần hủy.";
                    return RedirectToLocalOrHistory(returnUrl);
                }

                if (!order.Status.CanCustomerCancel())
                {
                    TempData["ErrorMessage"] = "Chỉ được hủy đơn khi đơn mới tạo hoặc đã duyệt nhưng chưa chuyển sang giao hàng.";
                    return RedirectToLocalOrHistory(returnUrl, id);
                }

                bool result = await SalesDataService.CancelOrderAsync(id);
                TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                    ? "Đơn hàng đã được hủy thành công."
                    : "Không thể hủy đơn hàng ở thời điểm hiện tại.";

                return RedirectToLocalOrHistory(returnUrl, id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi huy don hang {OrderId} cua customer {CustomerId}", id, User.GetCustomerId());
                TempData["ErrorMessage"] = "Không thể hủy đơn hàng lúc này. Vui lòng thử lại sau.";
                return RedirectToLocalOrHistory(returnUrl, id);
            }
        }

        private IActionResult RedirectToLocalOrHistory(string returnUrl, int orderId = 0)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (orderId > 0)
                return RedirectToAction(nameof(Detail), new { id = orderId });

            return RedirectToAction(nameof(History));
        }
    }
}
