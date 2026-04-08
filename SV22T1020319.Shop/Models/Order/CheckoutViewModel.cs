using SV22T1020319.Models.Sales;
using System.ComponentModel.DataAnnotations;

namespace SV22T1020319.Shop.Models.Order
{
    public class CheckoutViewModel
    {
        [Display(Name = "Tỉnh/Thành phố")]
        [Required(ErrorMessage = "Vui lòng chọn tỉnh/thành giao hàng")]
        public string DeliveryProvince { get; set; } = string.Empty;

        [Display(Name = "Địa chỉ giao hàng")]
        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
        public string DeliveryAddress { get; set; } = string.Empty;

        public List<OrderDetailViewInfo> Items { get; set; } = new();
    }
}
