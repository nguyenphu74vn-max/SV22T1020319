using SV22T1020319.Models.Catalog;

namespace SV22T1020319.Shop.Models.Catalog
{
    public class ProductDetailsViewModel
    {
        public Product Product { get; set; } = new Product();
        public List<ProductAttribute> Attributes { get; set; } = new();
        public List<ProductPhoto> Photos { get; set; } = new();
    }
}
