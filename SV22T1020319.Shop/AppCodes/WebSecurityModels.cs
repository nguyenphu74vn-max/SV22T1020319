using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace SV22T1020319.Shop
{
    /// <summary>
    /// Thông tin tài khoản người dùng được lưu trong phiên đăng nhập (cookie)
    /// </summary>
    public class WebUserData
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? DisplayName { get; set; }
        public string? Email { get; set; }
        public string? Photo { get; set; }
        public List<string>? Roles { get; set; }

        private List<Claim> Claims
        {
            get
            {
                List<Claim> claims = new List<Claim>()
                {
                    new Claim(nameof(UserId), UserId ?? string.Empty),
                    new Claim(nameof(UserName), UserName ?? string.Empty),
                    new Claim(nameof(DisplayName), DisplayName ?? string.Empty),
                    new Claim(nameof(Email), Email ?? string.Empty),
                    new Claim(nameof(Photo), Photo ?? string.Empty)
                };

                if (Roles != null)
                    foreach (var role in Roles)
                        claims.Add(new Claim(ClaimTypes.Role, role));

                return claims;
            }
        }

        public ClaimsPrincipal CreatePrincipal()
        {
            var claimIdentity = new ClaimsIdentity(Claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(claimIdentity);
        }
    }

    public class WebUserRoles
    {
        public const string Administrator = "admin";
        public const string DataManager = "datamanager";
        public const string Sales = "sales";
        public const string Customer = "customer";
    }

    public static class WebUserExtensions
    {
        public static WebUserData? GetUserData(this ClaimsPrincipal principal)
        {
            try
            {
                if (principal == null || principal.Identity == null || !principal.Identity.IsAuthenticated)
                    return null;

                var userData = new WebUserData();
                userData.UserId = principal.FindFirstValue(nameof(userData.UserId));
                userData.UserName = principal.FindFirstValue(nameof(userData.UserName));
                userData.DisplayName = principal.FindFirstValue(nameof(userData.DisplayName));
                userData.Email = principal.FindFirstValue(nameof(userData.Email));
                userData.Photo = principal.FindFirstValue(nameof(userData.Photo));
                userData.Roles = principal.FindAll(ClaimTypes.Role).Select(m => m.Value).ToList();
                return userData;
            }
            catch
            {
                return null;
            }
        }

        public static int GetCustomerId(this ClaimsPrincipal principal)
        {
            var user = principal.GetUserData();
            if (user == null)
                return 0;

            return int.TryParse(user.UserId, out int customerId) ? customerId : 0;
        }
    }
}
