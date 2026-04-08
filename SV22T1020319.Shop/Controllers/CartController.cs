using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Sales;

namespace SV22T1020319.Shop.Controllers
{
    public class CartController : Controller
    {
        private readonly ILogger<CartController> _logger;

        public CartController(ILogger<CartController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View(ShoppingCartService.GetShoppingCart());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1, string returnUrl = "")
        {
            try
            {
                if (productId <= 0 || quantity <= 0)
                {
                    TempData["ErrorMessage"] = "Thông tin mặt hàng không hợp lệ.";
                    return RedirectBack(returnUrl);
                }

                var product = await CatalogDataService.GetProductAsync(productId);
                if (product == null || !product.IsSelling)
                {
                    TempData["ErrorMessage"] = "Mặt hàng không tồn tại hoặc đã ngừng bán.";
                    return RedirectBack(returnUrl);
                }

                ShoppingCartService.AddCartItem(new OrderDetailViewInfo()
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Unit = product.Unit,
                    Photo = product.Photo ?? "nophoto.png",
                    Quantity = quantity,
                    SalePrice = product.Price
                });

                TempData["SuccessMessage"] = "Đã thêm mặt hàng vào giỏ hàng.";
                return RedirectBack(returnUrl, nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi them mat hang {ProductId} vao gio", productId);
                TempData["ErrorMessage"] = "Không thể thêm mặt hàng vào giỏ lúc này.";
                return RedirectBack(returnUrl, nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(int productId, int quantity)
        {
            try
            {
                if (productId <= 0)
                {
                    TempData["ErrorMessage"] = "Mã mặt hàng không hợp lệ.";
                    return RedirectToAction(nameof(Index));
                }

                var item = ShoppingCartService.GetCartItem(productId);
                if (item == null)
                {
                    TempData["ErrorMessage"] = "Mặt hàng không có trong giỏ.";
                    return RedirectToAction(nameof(Index));
                }

                if (quantity <= 0)
                {
                    ShoppingCartService.RemoveCartItem(productId);
                    TempData["SuccessMessage"] = "Đã xóa mặt hàng khỏi giỏ.";
                }
                else
                {
                    ShoppingCartService.UpdateCartItem(productId, quantity, item.SalePrice);
                    TempData["SuccessMessage"] = "Đã cập nhật giỏ hàng.";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi cap nhat gio hang voi mat hang {ProductId}", productId);
                TempData["ErrorMessage"] = "Không thể cập nhật giỏ hàng lúc này.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            try
            {
                ShoppingCartService.RemoveCartItem(productId);
                TempData["SuccessMessage"] = "Đã xóa mặt hàng khỏi giỏ.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi xoa mat hang {ProductId} khoi gio", productId);
                TempData["ErrorMessage"] = "Không thể xóa mặt hàng khỏi giỏ.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            try
            {
                ShoppingCartService.ClearCart();
                TempData["SuccessMessage"] = "Đã xóa toàn bộ giỏ hàng.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi xoa toan bo gio hang");
                TempData["ErrorMessage"] = "Không thể xóa giỏ hàng lúc này.";
                return RedirectToAction(nameof(Index));
            }
        }

        private IActionResult RedirectBack(string returnUrl, string fallbackAction = "Index")
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(fallbackAction);
        }
    }
}
