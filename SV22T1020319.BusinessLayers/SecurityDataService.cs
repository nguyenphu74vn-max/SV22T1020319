using SV22T1020319.DataLayers.SQLServer;
using SV22T1020319.Models.Partner;
using SV22T1020319.Models.Security;

namespace SV22T1020319.BusinessLayers
{
    /// <summary>
    /// Lớp các chức năng về bảo mật.
    /// </summary>
    public static class SecurityDataService
    {
        private static readonly CustomerRepository customerDB;
        private static readonly UserAccountRepository userAccountDB;

        static SecurityDataService()
        {
            customerDB = new CustomerRepository(Configuration.ConnectionString);
            userAccountDB = new UserAccountRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Xác thực tài khoản khách hàng theo email và mật khẩu.
        /// </summary>
        public static async Task<UserAccount?> AuthenticateAsync(string userName, string password)
        {
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
                return null;

            return await customerDB.AuthorizeCustomerAsync(userName.Trim().ToLower(), password.Trim());
        }

        /// <summary>
        /// Đăng ký tài khoản khách hàng mới trực tiếp trên bảng Customers.
        /// </summary>
        public static async Task<int> RegisterCustomerAccountAsync(Customer customer, string password)
        {
            if (customer == null)
                return 0;

            customer.CustomerName = customer.CustomerName?.Trim() ?? string.Empty;
            customer.ContactName = customer.ContactName?.Trim() ?? string.Empty;
            customer.Email = customer.Email?.Trim().ToLower() ?? string.Empty;
            customer.Address = NormalizeOptional(customer.Address);
            customer.Phone = NormalizeOptional(customer.Phone);
            customer.Province = NormalizeOptional(customer.Province);
            customer.IsLocked = false;

            if (string.IsNullOrWhiteSpace(customer.CustomerName))
                return 0;
            if (string.IsNullOrWhiteSpace(customer.ContactName))
                return 0;
            if (string.IsNullOrWhiteSpace(customer.Email))
                return 0;
            if (string.IsNullOrWhiteSpace(password))
                return 0;

            if (!await customerDB.ValidateEmailAsync(customer.Email))
                return 0;

            return await customerDB.AddAsync(customer, password.Trim());
        }

        /// <summary>
        /// Đổi mật khẩu tài khoản khách hàng theo email.
        /// </summary>
        public static async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
                return false;

            return await customerDB.ChangePasswordAsync(userName.Trim().ToLower(), password.Trim());
        }

        /// <summary>
        /// Xác thực tài khoản người quản trị/nhân viên
        /// </summary>
        public static async Task<UserAccount?> AuthenticateUserAsync(string userName, string password)
        {
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
                return null;

            return await userAccountDB.AuthorizeAsync(userName.Trim(), password);
        }

        public static async Task<bool> ChangeUserPasswordAsync(string userName, string password)
        {
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
                return false;

            return await userAccountDB.ChangePasswordAsync(userName.Trim(), password);
        }

        /// <summary>
        /// Tạo đối tượng UserAccount từ thông tin khách hàng để dùng cho cookie đăng nhập.
        /// </summary>
        public static UserAccount CreateCustomerUserAccount(Customer customer)
        {
            return new UserAccount()
            {
                UserId = customer.CustomerID.ToString(),
                UserName = customer.Email?.Trim().ToLower() ?? string.Empty,
                DisplayName = customer.CustomerName,
                Email = customer.Email?.Trim().ToLower() ?? string.Empty,
                Photo = "nophoto.png",
                RoleNames = "customer"
            };
        }

        private static string? NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
