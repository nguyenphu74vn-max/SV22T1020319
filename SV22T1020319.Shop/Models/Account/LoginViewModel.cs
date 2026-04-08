using System.ComponentModel.DataAnnotations;

namespace SV22T1020319.Shop.Models.Account
{
    public class LoginViewModel
    {
        [Display(Name = "Email đăng nhập")]
        [Required(ErrorMessage = "Vui lòng nhập email đăng nhập")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string UserName { get; set; } = string.Empty;

        [Display(Name = "Mật khẩu")]
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        public string Password { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }
}
