using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Catalog;
using SV22T1020319.Models.Common;
using SV22T1020319.Shop.Models;
using System.Diagnostics;

namespace SV22T1020319.Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var productSearch = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 0,
                    SearchValue = string.Empty,
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };

                var categorySearch = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = 0,
                    SearchValue = string.Empty
                };

                var productResult = await CatalogDataService.ListProductsAsync(productSearch);
                var categoryResult = await CatalogDataService.ListCategoriesAsync(categorySearch);

                var sellingProducts = productResult.DataItems
                    .Where(p => p.IsSelling)
                    .OrderByDescending(p => p.ProductID)
                    .ToList();

                var categoryCards = categoryResult.DataItems
                    .Select(c => new HomeCategoryCard()
                    {
                        CategoryID = c.CategoryID,
                        CategoryName = c.CategoryName,
                        Description = string.IsNullOrWhiteSpace(c.Description) ? "Khám phá các sản phẩm nổi bật trong danh mục này." : c.Description,
                        ProductCount = sellingProducts.Count(p => p.CategoryID == c.CategoryID)
                    })
                    .OrderByDescending(c => c.ProductCount)
                    .ThenBy(c => c.CategoryName)
                    .Take(6)
                    .ToList();

                var model = new HomePageViewModel()
                {
                    AppName = string.IsNullOrWhiteSpace(ApplicationContext.AppName) ? "LiteCommerce Shop" : ApplicationContext.AppName,
                    SellingProductCount = sellingProducts.Count,
                    CategoryCount = categoryResult.DataItems.Count,
                    CartCount = ShoppingCartService.GetShoppingCart().Count,
                    Categories = categoryCards,
                    FeaturedProducts = sellingProducts.Take(8).ToList()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi tai trang chu cua hang");
                TempData["ErrorMessage"] = "Không thể tải dữ liệu trang chủ lúc này. Vui lòng thử lại sau.";

                return View(new HomePageViewModel()
                {
                    AppName = string.IsNullOrWhiteSpace(ApplicationContext.AppName) ? "LiteCommerce Shop" : ApplicationContext.AppName,
                    CartCount = ShoppingCartService.GetShoppingCart().Count
                });
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
