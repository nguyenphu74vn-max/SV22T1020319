using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020319.BusinessLayers;
using SV22T1020319.Models.Catalog;

namespace SV22T1020319.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý mặt hàng: thêm, sửa, xóa sản phẩm,
    /// quản lý thuộc tính (Attribute) và hình ảnh (Photo) của từng sản phẩm.
    /// </summary>
    [Authorize]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearchInput";

        /// <summary>
        /// Hiển thị trang danh sách mặt hàng.
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            return View(input);
        }

        /// <summary>
        /// Thực hiện tìm kiếm mặt hàng, trả về partial kết quả.
        /// </summary>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var results = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(results);
        }

        /// <summary>
        /// Hiển thị form thêm mới mặt hàng.
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";
            var model = new Product()
            {
                ProductID = 0,
                IsSelling = true
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin mặt hàng theo ID.
        /// </summary>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        /// <summary>
        /// Lưu dữ liệu mặt hàng (thêm mới hoặc cập nhật), bao gồm upload ảnh đại diện.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật mặt hàng";

                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Tên mặt hàng không được để trống");
                if (string.IsNullOrWhiteSpace(data.Unit))
                    ModelState.AddModelError(nameof(data.Unit), "Đơn vị tính không được để trống");
                if (data.Price < 0)
                    ModelState.AddModelError(nameof(data.Price), "Giá không hợp lệ");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // Xử lý upload ảnh đại diện
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.GetSharedImageFolderPath("products"), fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";
                if (string.IsNullOrEmpty(data.ProductDescription)) data.ProductDescription = "";

                if (data.ProductID == 0)
                    data.ProductID = await CatalogDataService.AddProductAsync(data);
                else
                    await CatalogDataService.UpdateProductAsync(data);

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch
            {
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng thử lại sau.");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Hiển thị trang xác nhận xóa mặt hàng (GET) và thực hiện xóa (POST).
        /// </summary>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");
            ViewBag.CanDelete = !await CatalogDataService.IsUsedProductAsync(id);
            return View(model);
        }

        //=========================================================
        // THUỘC TÍNH (ATTRIBUTE)
        //=========================================================

        /// <summary>
        /// Hiển thị danh sách thuộc tính của một mặt hàng.
        /// </summary>
        public async Task<IActionResult> ListAttributes(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");

            ViewBag.Product = product;
            var attributes = await CatalogDataService.ListAttributesAsync(id);
            return View(attributes);
        }

        /// <summary>
        /// Hiển thị form thêm mới thuộc tính cho mặt hàng.
        /// </summary>
        public async Task<IActionResult> CreateAttribute(int id)
        {
            int productId = id;
            ViewBag.Title = "Thêm thuộc tính hàng hóa";
            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return RedirectToAction("Index");

            ViewBag.Product = product;
            var model = new ProductAttribute()
            {
                AttributeID = 0,
                ProductID = productId,
                DisplayOrder = 0
            };
            return View("EditAttribute", model);
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa thuộc tính của mặt hàng theo ID thuộc tính.
        /// </summary>
        public async Task<IActionResult> EditAttribute(long id)
        {
            ViewBag.Title = "Cập nhật thuộc tính hàng hóa";
            var model = await CatalogDataService.GetAttributeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            var product = await CatalogDataService.GetProductAsync(model.ProductID);
            ViewBag.Product = product;
            return View(model);
        }

        /// <summary>
        /// Lưu thuộc tính mặt hàng (thêm mới hoặc cập nhật).
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            try
            {
                ViewBag.Title = data.AttributeID == 0 ? "Thêm thuộc tính hàng hóa" : "Cập nhật thuộc tính hàng hóa";

                if (string.IsNullOrWhiteSpace(data.AttributeName))
                    ModelState.AddModelError(nameof(data.AttributeName), "Tên thuộc tính không được để trống");
                if (string.IsNullOrWhiteSpace(data.AttributeValue))
                    ModelState.AddModelError(nameof(data.AttributeValue), "Giá trị thuộc tính không được để trống");

                if (!ModelState.IsValid)
                {
                    var product = await CatalogDataService.GetProductAsync(data.ProductID);
                    ViewBag.Product = product;
                    return View("EditAttribute", data);
                }

                if (data.AttributeID == 0)
                    await CatalogDataService.AddAttributeAsync(data);
                else
                    await CatalogDataService.UpdateAttributeAsync(data);

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch
            {
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng thử lại sau.");
                var product = await CatalogDataService.GetProductAsync(data.ProductID);
                ViewBag.Product = product;
                return View("EditAttribute", data);
            }
        }

        /// <summary>
        /// Xóa thuộc tính của mặt hàng.
        /// </summary>
        public async Task<IActionResult> DeleteAttribute(long id)
        {
            var attribute = await CatalogDataService.GetAttributeAsync(id);
            if (attribute == null)
                return RedirectToAction("Index");

            int productId = attribute.ProductID;
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteAttributeAsync(id);
                return RedirectToAction("Edit", new { id = productId });
            }

            ViewBag.Product = await CatalogDataService.GetProductAsync(productId);
            return View(attribute);
        }

        //=========================================================
        // HÌNH ẢNH (PHOTO)
        //=========================================================

        /// <summary>
        /// Hiển thị danh sách hình ảnh của một mặt hàng.
        /// </summary>
        public async Task<IActionResult> ListPhotos(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");

            ViewBag.Product = product;
            var photos = await CatalogDataService.ListPhotosAsync(id);
            return View(photos);
        }

        /// <summary>
        /// Hiển thị form thêm ảnh mới cho mặt hàng.
        /// </summary>
        public async Task<IActionResult> CreatePhoto(int id)
        {
            int productId = id;
            ViewBag.Title = "Thêm ảnh hàng hóa";
            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return RedirectToAction("Index");

            ViewBag.Product = product;
            var model = new ProductPhoto()
            {
                PhotoID = 0,
                ProductID = productId,
                DisplayOrder = 0,
                IsHidden = false
            };
            return View("EditPhoto", model);
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin ảnh hàng hóa theo ID ảnh.
        /// </summary>
        public async Task<IActionResult> EditPhoto(long id)
        {
            ViewBag.Title = "Cập nhật ảnh hàng hóa";
            var model = await CatalogDataService.GetPhotoAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            var product = await CatalogDataService.GetProductAsync(model.ProductID);
            ViewBag.Product = product;
            return View(model);
        }

        /// <summary>
        /// Lưu ảnh mặt hàng (thêm mới hoặc cập nhật), bao gồm upload file ảnh.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.PhotoID == 0 ? "Thêm ảnh hàng hóa" : "Cập nhật ảnh hàng hóa";

                // Upload file ảnh mới
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.GetSharedImageFolderPath("products"), fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                if (string.IsNullOrWhiteSpace(data.Photo))
                    ModelState.AddModelError(nameof(data.Photo), "Vui lòng chọn ảnh");

                if (!ModelState.IsValid)
                {
                    var product = await CatalogDataService.GetProductAsync(data.ProductID);
                    ViewBag.Product = product;
                    return View("EditPhoto", data);
                }

                if (string.IsNullOrEmpty(data.Description)) data.Description = "";

                if (data.PhotoID == 0)
                    await CatalogDataService.AddPhotoAsync(data);
                else
                    await CatalogDataService.UpdatePhotoAsync(data);

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch
            {
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng thử lại sau.");
                var product = await CatalogDataService.GetProductAsync(data.ProductID);
                ViewBag.Product = product;
                return View("EditPhoto", data);
            }
        }

        /// <summary>
        /// Xóa ảnh của mặt hàng.
        /// </summary>
        public async Task<IActionResult> DeletePhoto(long id)
        {
            var photo = await CatalogDataService.GetPhotoAsync(id);
            if (photo == null)
                return RedirectToAction("Index");

            int productId = photo.ProductID;
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeletePhotoAsync(id);
                return RedirectToAction("Edit", new { id = productId });
            }

            ViewBag.Product = await CatalogDataService.GetProductAsync(productId);
            return View(photo);
        }
    }
}
