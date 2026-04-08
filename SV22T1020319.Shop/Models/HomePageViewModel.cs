using SV22T1020319.Models.Catalog;

namespace SV22T1020319.Shop.Models
{
    public class HomePageViewModel
    {
        public string AppName { get; set; } = "LiteCommerce Shop";
        public int SellingProductCount { get; set; }
        public int CategoryCount { get; set; }
        public int CartCount { get; set; }
        public List<HomeCategoryCard> Categories { get; set; } = new();
        public List<Product> FeaturedProducts { get; set; } = new();
    }

    public class HomeCategoryCard
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int ProductCount { get; set; }
    }
}
