using SV22T1020319.Models.Partner;

namespace SV22T1020319.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu trên Customer
    /// </summary>
    public interface ICustomerRepository : IGenericRepository<Customer>
    {
        /// <summary>
        /// Thêm mới khách hàng kèm mật khẩu đăng nhập.
        /// </summary>
        /// <param name="data">Thông tin khách hàng.</param>
        /// <param name="password">Mật khẩu đã được băm.</param>
        /// <returns>Mã khách hàng mới.</returns>
        Task<int> AddAsync(Customer data, string password);

        /// <summary>
        /// Đổi mật khẩu khách hàng theo email.
        /// </summary>
        /// <param name="email">Email đăng nhập của khách hàng.</param>
        /// <param name="password">Mật khẩu đã được băm.</param>
        /// <returns>True nếu đổi thành công.</returns>
        Task<bool> ChangePasswordAsync(string email, string password);

        /// <summary>
        /// Kiểm tra xem một địa chỉ email có hợp lệ hay không?
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">
        /// Nếu id = 0: Kiểm tra email của khách hàng mới.
        /// Nếu id <> 0: Kiểm tra email đối với khách hàng đã tồn tại
        /// </param>
        /// <returns></returns>
        Task<bool> ValidateEmailAsync(string email, int id = 0);
    }
}
