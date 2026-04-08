using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Catalog;
using SV22T1020319.Models.Common;
using SV22T1020319.Shop.Models.Catalog;

namespace SV22T1020319.Shop.Controllers
{
    public class ProductController : Controller
    {
        private readonly ILogger<ProductController> _logger;

        public ProductController(ILogger<ProductController> logger)
        {
            _logger = logger;
        }

        public async Task<IActionResult> Index(ProductSearchInput input)
        {
            try
            {
                input ??= new ProductSearchInput();
                if (input.Page <= 0)
                    input.Page = 1;
                if (input.PageSize <= 0)
                    input.PageSize = ApplicationContext.PageSize > 0 ? ApplicationContext.PageSize : 12;
                input.SearchValue ??= string.Empty;

                var searchAll = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 0,
                    SearchValue = input.SearchValue,
                    CategoryID = input.CategoryID,
                    SupplierID = input.SupplierID,
                    MinPrice = input.MinPrice,
                    MaxPrice = input.MaxPrice
                };

                var allResult = await CatalogDataService.ListProductsAsync(searchAll);
                var sellingItems = allResult.DataItems.Where(m => m.IsSelling).ToList();
                var result = new PagedResult<Product>()
                {
                    Page = input.Page,
                    PageSize = input.PageSize,
                    RowCount = sellingItems.Count,
                    DataItems = sellingItems.Skip((input.Page - 1) * input.PageSize).Take(input.PageSize).ToList()
                };

                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi tai danh muc mat hang");
                TempData["ErrorMessage"] = "Không thể tải danh mục mặt hàng lúc này.";
                return View(new PagedResult<Product>()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize > 0 ? ApplicationContext.PageSize : 12,
                    RowCount = 0,
                    DataItems = new List<Product>()
                });
            }
        }

        public async Task<IActionResult> Detail(int id)
        {
            try
            {
                var product = await CatalogDataService.GetProductAsync(id);
                if (product == null || !product.IsSelling)
                {
                    TempData["ErrorMessage"] = "Mặt hàng không tồn tại hoặc đã ngừng bán.";
                    return RedirectToAction(nameof(Index));
                }

                var photos = await CatalogDataService.ListPhotosAsync(id);
                var attributes = await CatalogDataService.ListAttributesAsync(id);

                return View(new ProductDetailsViewModel()
                {
                    Product = product,
                    Photos = photos.Where(m => !m.IsHidden).ToList(),
                    Attributes = attributes.OrderBy(m => m.DisplayOrder).ToList()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi tai chi tiet mat hang {ProductId}", id);
                TempData["ErrorMessage"] = "Không thể tải thông tin chi tiết mặt hàng.";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
