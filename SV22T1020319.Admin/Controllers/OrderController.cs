using SV22T1020319.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Catalog;
using SV22T1020319.Models.Sales;

namespace SV22T1020319.Admin.Controllers
{
    [Authorize(Roles =$"{WebUserRoles.Sales},{WebUserRoles.Administrator}")]
    public class OrderController : Controller
    {
        private const int PAGESIZE = 10;
        private const string ORDER_SEARCH = "OrderSearchInput";
        private const string SEARCH_PRODUCT = "SearchProductToSale";

        public IActionResult Index()
        {
            ViewBag.Title = "Quản lý đơn hàng";

            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = PAGESIZE,
                    SearchValue = "",
                    Status = (OrderStatusEnum)0,
                    DateFrom = null,
                    DateTo = null
                };
            }

            return View(input);
        }

        [HttpPost]
        public IActionResult Search(OrderSearchInput input)
        {
            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = PAGESIZE,
                    SearchValue = "",
                    Status = (OrderStatusEnum)0,
                    DateFrom = null,
                    DateTo = null
                };
            }

            if (input.Page <= 0)
                input.Page = 1;

            if (input.PageSize <= 0)
                input.PageSize = PAGESIZE;

            if (input.SearchValue == null)
                input.SearchValue = "";

            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> SearchResult(int page = 1, string searchValue = "", OrderStatusEnum status = (OrderStatusEnum)0, string dateFrom = "", string dateTo = "")
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = page,
                    PageSize = PAGESIZE,
                    SearchValue = searchValue ?? "",
                    Status = status,
                    DateFrom = ParseDateString(dateFrom),
                    DateTo = ParseDateString(dateTo)
                };
            }

            input.Page = page;
            if (input.PageSize <= 0)
                input.PageSize = PAGESIZE;

            input.SearchValue = searchValue ?? "";
            input.Status = status;
            input.DateFrom = ParseDateString(dateFrom);
            input.DateTo = ParseDateString(dateTo);

            ApplicationContext.SetSessionData(ORDER_SEARCH, input);

            var result = await SalesDataService.ListOrdersAsync(input);
            return View(result);
        }

        public async Task<IActionResult> Detail(int id)
        {
            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            var orderDetails = await SalesDataService.ListDetailsAsync(id);
            if (orderDetails != null)
            {
                ViewBag.OrderDetails = orderDetails;
            }

            ViewBag.Title = "Chi tiết đơn hàng";

            return View(data);
        }

        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 8,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }

            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 8,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }

            if (input.Page <= 0)
                input.Page = 1;

            if (input.PageSize <= 0)
                input.PageSize = 8;

            if (input.SearchValue == null)
                input.SearchValue = "";

            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(SEARCH_PRODUCT, input);
            return View(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productId = 0, int quantity = 0, decimal price = 0, decimal salePrice = 0)
        {
            if (productId <= 0)
                return Json(new ApiResult(0, "Mã mặt hàng không hợp lệ"));

            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));

            decimal finalPrice = salePrice > 0 ? salePrice : price;
            if (finalPrice <= 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));

            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng này đã ngưng bán"));

            var item = new OrderDetailViewInfo()
            {
                ProductID = productId,
                ProductName = product.ProductName ?? "",
                Unit = product.Unit ?? "",
                Photo = product.Photo ?? "",
                Quantity = quantity,
                SalePrice = finalPrice
            };

            ShoppingCartService.AddCartItem(item);
            return Json(new ApiResult(1, ""));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa đơn hàng";
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string returnUrl = "")
        {
            try
            {
                await SalesDataService.DeleteOrderAsync(id);

                if (!string.IsNullOrWhiteSpace(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                return Json(new { Status = 0, Message = "Lỗi khi xóa đơn hàng: " + ex.Message });
            }
        }

        public IActionResult EditCartItem(int productId)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item);
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            if (productID <= 0)
                return Json(new ApiResult(0, "Mã mặt hàng không hợp lệ"));

            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));

            if (salePrice < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1, ""));
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart == null || cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng đang trống"));

            if (string.IsNullOrWhiteSpace(province))
                return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành giao hàng"));

            if (string.IsNullOrWhiteSpace(address))
                return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            try
            {
                int orderID = await SalesDataService.AddOrderAsync(customerID, address, province);

                foreach (var item in cart)
                {
                    await SalesDataService.AddDetailAsync(new OrderDetail()
                    {
                        OrderID = orderID,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.SalePrice
                    });
                }

                ShoppingCartService.ClearCart();
                return Json(new ApiResult(orderID, ""));
            }
            catch (Exception)
            {
                return Json(new ApiResult(0, "Lỗi khi tạo đơn hàng"));
            }
        }

        public IActionResult DeleteCartItem(int productId)
        {
            if (Request.Method == "POST")
            {
                ShoppingCartService.RemoveCartItem(productId);
                return Json(new ApiResult(1, ""));
            }

            ViewBag.ProductID = productId;
            return PartialView();
        }

        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartService.ClearCart();
                return Json(new ApiResult(1, ""));
            }

            return PartialView();
        }


        /// <summary>
        /// Lấy thông tin khách hàng theo ID (trả về JSON để tự động điền form)
        /// </summary>
        public async Task<IActionResult> GetCustomer(int id = 0)
        {
            if (id <= 0)
                return Json(null);

            var customer = await PartnerDataService.GetCustomerAsync(id);
            if (customer == null)
                return Json(null);

            return Json(new
            {
                province = customer.Province ?? "",
                address = customer.Address ?? ""
            });
        }

        // Accept
        public IActionResult Accept(int id = 0)
        {
            return PartialView(id);
        }

        [HttpPost]
        public async Task<IActionResult> Accept(int id, bool isSubmit = true)
        {
            try
            {
                int employeeID = Convert.ToInt32(User.GetUserData()?.UserId);
                await SalesDataService.AcceptOrderAsync(id, employeeID);
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                return RedirectToAction("Index");
            }
        }

        // Reject
        public IActionResult Reject(int id = 0)
        {
            return PartialView(id);
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id, bool isSubmit = true)
        {
            try
            {
                int employeeID = Convert.ToInt32(User.GetUserData()?.UserId);
                await SalesDataService.RejectOrderAsync(id, employeeID);
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                return RedirectToAction("Index");
            }
        }

        // Cancel
        public IActionResult Cancel(int id = 0)
        {
            return PartialView(id);
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id, bool isSubmit = true)
        {
            try
            {
                await SalesDataService.CancelOrderAsync(id);
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                return RedirectToAction("Index");
            }
        }

        // Shipping
        public IActionResult Shipping(int id = 0)
        {
            ViewBag.OrderID = id;
            return PartialView("Shipping", id);
        }

        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID)
        {
            try
            {
                await SalesDataService.ShipOrderAsync(id, shipperID);
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                return RedirectToAction("Index");
            }
        }

        // Finish
        public IActionResult Finish(int id = 0)
        {
            return PartialView(id);
        }

        [HttpPost]
        public async Task<IActionResult> Finish(int id, bool isSubmit = true)
        {
            try
            {
                await SalesDataService.CompleteOrderAsync(id);
                return RedirectToAction("Detail", new { id = id });
            }
            catch (Exception)
            {
                return RedirectToAction("Index");
            }
        }

        public async Task<IActionResult> EditDetail(int id = 0, int productId = 0)
        {
            var model = await SalesDataService.GetDetailAsync(id, productId);
            if (model == null)
                return RedirectToAction("Index");

            return PartialView(model);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateDetail(int id, int productID, int quantity, decimal salePrice)
        {
            try
            {
                await SalesDataService.UpdateDetailAsync(new OrderDetail()
                {
                    OrderID = id,
                    ProductID = productID,
                    Quantity = quantity,
                    SalePrice = salePrice
                });
            }
            catch { }
            return RedirectToAction("Detail", new { id = id });
        }

        public async Task<IActionResult> DeleteDetail(int id = 0, int productId = 0)
        {
            try
            {
                await SalesDataService.DeleteDetailAsync(id, productId);
            }
            catch { }
            return RedirectToAction("Detail", new { id = id });
        }

        /// <summary>
        /// Helper method to parse string date to nullable DateTime
        /// </summary>
        private DateTime? ParseDateString(string dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString))
                return null;

            if (DateTime.TryParse(dateString, out var result))
                return result;

            return null;
        }
    }
}