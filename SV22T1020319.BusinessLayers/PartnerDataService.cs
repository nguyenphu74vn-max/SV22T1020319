using SV22T1020319.BusinessLayers;
using SV22T1020319.DataLayers.Interfaces;
using SV22T1020319.DataLayers.SQLServer;
using SV22T1020319.Models.Common;
using SV22T1020319.Models.Partner;

/// <summary>
/// Cung cấp các chức năng xử lý dữ liệu liên quan đến các đối tác của hệ thống
/// bao gồm: nhà cung cấp (Supplier), khách hàng (Customer) và người giao hàng (Shipper)
/// </summary>
public static class PartnerDataService
{
    private static readonly IGenericRepository<Supplier> supplierDB;
    private static readonly ICustomerRepository customerDB;
    private static readonly IGenericRepository<Shipper> shipperDB;

    /// <summary>
    /// Ctor
    /// </summary>
    static PartnerDataService()
    {
        supplierDB = new SupplierRepository(Configuration.ConnectionString);
        customerDB = new CustomerRepository(Configuration.ConnectionString);
        shipperDB = new ShipperRepository(Configuration.ConnectionString);
    }

    #region Supplier

    /// <summary>
    /// Tìm kiếm và lấy danh sách nhà cung cấp dưới dạng phân trang.
    /// </summary>
    /// <param name="input">
    /// Thông tin tìm kiếm và phân trang (từ khóa tìm kiếm, trang cần hiển thị, số dòng mỗi trang).
    /// </param>
    /// <returns>
    /// Kết quả tìm kiếm dưới dạng danh sách nhà cung cấp có phân trang.
    /// </returns>
    public static async Task<PagedResult<Supplier>> ListSuppliersAsync(PaginationSearchInput input)
    {
        return await supplierDB.ListAsync(input);
    }

    /// <summary>
    /// Lấy thông tin chi tiết của một nhà cung cấp dựa vào mã nhà cung cấp.
    /// </summary>
    /// <param name="supplierID">Mã nhà cung cấp cần tìm.</param>
    /// <returns>
    /// Đối tượng Supplier nếu tìm thấy, ngược lại trả về null.
    /// </returns>
    public static async Task<Supplier?> GetSupplierAsync(int supplierID)
    {
        return await supplierDB.GetAsync(supplierID);
    }

    /// <summary>
    /// Bổ sung một nhà cung cấp mới vào hệ thống.
    /// </summary>
    /// <param name="data">Thông tin nhà cung cấp cần bổ sung.</param>
    /// <returns>Mã nhà cung cấp được tạo mới.</returns>
    public static async Task<int> AddSupplierAsync(Supplier data)
    {
        data = PrepareSupplier(data, false);
        return await supplierDB.AddAsync(data);
    }

    /// <summary>
    /// Cập nhật thông tin của một nhà cung cấp.
    /// </summary>
    /// <param name="data">Thông tin nhà cung cấp cần cập nhật.</param>
    /// <returns>
    /// True nếu cập nhật thành công, ngược lại False.
    /// </returns>
    public static async Task<bool> UpdateSupplierAsync(Supplier data)
    {
        data = PrepareSupplier(data, true);
        return await supplierDB.UpdateAsync(data);
    }

    /// <summary>
    /// Xóa một nhà cung cấp dựa vào mã nhà cung cấp.
    /// </summary>
    /// <param name="supplierID">Mã nhà cung cấp cần xóa.</param>
    /// <returns>
    /// True nếu xóa thành công, False nếu nhà cung cấp đang được sử dụng
    /// hoặc việc xóa không thực hiện được.
    /// </returns>
    public static async Task<bool> DeleteSupplierAsync(int supplierID)
    {
        if (await supplierDB.IsUsedAsync(supplierID))
            return false;

        return await supplierDB.DeleteAsync(supplierID);
    }

    /// <summary>
    /// Kiểm tra xem một nhà cung cấp có đang được sử dụng trong dữ liệu hay không.
    /// </summary>
    /// <param name="supplierID">Mã nhà cung cấp cần kiểm tra.</param>
    /// <returns>
    /// True nếu nhà cung cấp đang được sử dụng, ngược lại False.
    /// </returns>
    public static async Task<bool> IsUsedSupplierAsync(int supplierID)
    {
        return await supplierDB.IsUsedAsync(supplierID);
    }

    #endregion

    #region Customer

    /// <summary>
    /// Tìm kiếm và lấy danh sách khách hàng dưới dạng phân trang.
    /// </summary>
    /// <param name="input">
    /// Thông tin tìm kiếm và phân trang.
    /// </param>
    /// <returns>
    /// Danh sách khách hàng phù hợp với điều kiện tìm kiếm.
    /// </returns>
    public static async Task<PagedResult<Customer>> ListCustomersAsync(PaginationSearchInput input)
    {
        return await customerDB.ListAsync(input);
    }

    /// <summary>
    /// Lấy thông tin chi tiết của một khách hàng dựa vào mã khách hàng.
    /// </summary>
    /// <param name="customerID">Mã khách hàng cần tìm.</param>
    /// <returns>
    /// Đối tượng Customer nếu tìm thấy, ngược lại trả về null.
    /// </returns>
    public static async Task<Customer?> GetCustomerAsync(int customerID)
    {
        return await customerDB.GetAsync(customerID);
    }

    /// <summary>
    /// Bổ sung một khách hàng mới vào hệ thống.
    /// </summary>
    /// <param name="data">Thông tin khách hàng cần bổ sung.</param>
    /// <returns>Mã khách hàng được tạo mới.</returns>
    public static async Task<int> AddCustomerAsync(Customer data)
    {
        data = await PrepareCustomerAsync(data, false);
        return await customerDB.AddAsync(data);
    }

    /// <summary>
    /// Bổ sung một khách hàng mới vào hệ thống kèm mật khẩu đăng nhập.
    /// </summary>
    /// <param name="data">Thông tin khách hàng cần bổ sung.</param>
    /// <param name="password">Mật khẩu đã được băm.</param>
    /// <returns>Mã khách hàng được tạo mới.</returns>
    public static async Task<int> AddCustomerAsync(Customer data, string password)
    {
        data = await PrepareCustomerAsync(data, false);
        BusinessDataValidator.Ensure(!string.IsNullOrWhiteSpace(password), "Mật khẩu khách hàng không được để trống.");
        return await customerDB.AddAsync(data, password.Trim());
    }

    /// <summary>
    /// Cập nhật thông tin của một khách hàng.
    /// </summary>
    /// <param name="data">Thông tin khách hàng cần cập nhật.</param>
    /// <returns>
    /// True nếu cập nhật thành công, ngược lại False.
    /// </returns>
    public static async Task<bool> UpdateCustomerAsync(Customer data)
    {
        data = await PrepareCustomerAsync(data, true);
        return await customerDB.UpdateAsync(data);
    }

    /// <summary>
    /// Xóa một khách hàng dựa vào mã khách hàng.
    /// </summary>
    /// <param name="customerID">Mã khách hàng cần xóa.</param>
    /// <returns>
    /// True nếu xóa thành công, False nếu khách hàng đang được sử dụng
    /// hoặc việc xóa không thực hiện được.
    /// </returns>
    public static async Task<bool> DeleteCustomerAsync(int customerID)
    {
        if (await customerDB.IsUsedAsync(customerID))
            return false;

        return await customerDB.DeleteAsync(customerID);
    }

    /// <summary>
    /// Kiểm tra xem một khách hàng có đang được sử dụng trong dữ liệu hay không.
    /// </summary>
    /// <param name="customerID">Mã khách hàng cần kiểm tra.</param>
    /// <returns>
    /// True nếu khách hàng đang được sử dụng, ngược lại False.
    /// </returns>
    public static async Task<bool> IsUsedCustomerAsync(int customerID)
    {
        return await customerDB.IsUsedAsync(customerID);
    }

    /// <summary>
    /// Kiểm tra xem email của khách hàng có hợp lệ không
    /// </summary>
    /// <param name="email">Địa chỉ email cần kiểm tra</param>
    /// <param name="customerID">
    /// Bằng 0 nếu kiểm tra email đối với khách hàng mới.
    /// Khác 0 nếu kiểm tra email của khách hàng có mã là <paramref name="customerID"/>
    /// </param>
    /// <returns></returns>
    public static async Task<bool> ValidatelCustomerEmailAsync(string email, int customerID = 0)
    {
        return await customerDB.ValidateEmailAsync(email, customerID);
    }

    /// <summary>
    /// Đổi mật khẩu cho khách hàng theo mã khách hàng.
    /// </summary>
    /// <param name="customerID">Mã khách hàng.</param>
    /// <param name="password">Mật khẩu đã được băm.</param>
    /// <returns>True nếu đổi mật khẩu thành công.</returns>
    public static async Task<bool> ChangeCustomerPasswordAsync(int customerID, string password)
    {
        BusinessDataValidator.Ensure(customerID > 0, "Khách hàng không hợp lệ.");
        BusinessDataValidator.Ensure(!string.IsNullOrWhiteSpace(password), "Mật khẩu khách hàng không được để trống.");

        var customer = await customerDB.GetAsync(customerID);
        if (customer == null)
            return false;

        return await customerDB.ChangePasswordAsync(customer.Email, password.Trim());
    }

    #endregion

    #region Shipper

    /// <summary>
    /// Tìm kiếm và lấy danh sách người giao hàng dưới dạng phân trang.
    /// </summary>
    /// <param name="input">
    /// Thông tin tìm kiếm và phân trang.
    /// </param>
    /// <returns>
    /// Danh sách người giao hàng phù hợp với điều kiện tìm kiếm.
    /// </returns>
    public static async Task<PagedResult<Shipper>> ListShippersAsync(PaginationSearchInput input)
    {
        return await shipperDB.ListAsync(input);
    }

    /// <summary>
    /// Lấy thông tin chi tiết của một người giao hàng dựa vào mã người giao hàng.
    /// </summary>
    /// <param name="shipperID">Mã người giao hàng cần tìm.</param>
    /// <returns>
    /// Đối tượng Shipper nếu tìm thấy, ngược lại trả về null.
    /// </returns>
    public static async Task<Shipper?> GetShipperAsync(int shipperID)
    {
        return await shipperDB.GetAsync(shipperID);
    }

    /// <summary>
    /// Bổ sung một người giao hàng mới vào hệ thống.
    /// </summary>
    /// <param name="data">Thông tin người giao hàng cần bổ sung.</param>
    /// <returns>Mã người giao hàng được tạo mới.</returns>
    public static async Task<int> AddShipperAsync(Shipper data)
    {
        data = PrepareShipper(data, false);
        return await shipperDB.AddAsync(data);
    }

    /// <summary>
    /// Cập nhật thông tin của một người giao hàng.
    /// </summary>
    /// <param name="data">Thông tin người giao hàng cần cập nhật.</param>
    /// <returns>
    /// True nếu cập nhật thành công, ngược lại False.
    /// </returns>
    public static async Task<bool> UpdateShipperAsync(Shipper data)
    {
        data = PrepareShipper(data, true);
        return await shipperDB.UpdateAsync(data);
    }

    /// <summary>
    /// Xóa một người giao hàng dựa vào mã người giao hàng.
    /// </summary>
    /// <param name="shipperID">Mã người giao hàng cần xóa.</param>
    /// <returns>
    /// True nếu xóa thành công, False nếu người giao hàng đang được sử dụng
    /// hoặc việc xóa không thực hiện được.
    /// </returns>
    public static async Task<bool> DeleteShipperAsync(int shipperID)
    {
        if (await shipperDB.IsUsedAsync(shipperID))
            return false;

        return await shipperDB.DeleteAsync(shipperID);
    }

    /// <summary>
    /// Kiểm tra xem một người giao hàng có đang được sử dụng trong dữ liệu hay không.
    /// </summary>
    /// <param name="shipperID">Mã người giao hàng cần kiểm tra.</param>
    /// <returns>
    /// True nếu người giao hàng đang được sử dụng, ngược lại False.
    /// </returns>
    public static async Task<bool> IsUsedShipperAsync(int shipperID)
    {
        return await shipperDB.IsUsedAsync(shipperID);
    }

    #endregion

    private static Supplier PrepareSupplier(Supplier data, bool isUpdate)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (isUpdate)
            BusinessDataValidator.Ensure(data.SupplierID > 0, "Nhà cung cấp không hợp lệ.");

        data.SupplierName = BusinessDataValidator.RequireText(data.SupplierName, "Tên nhà cung cấp không được để trống.");
        data.ContactName = string.IsNullOrWhiteSpace(data.ContactName)
            ? data.SupplierName
            : data.ContactName.Trim();
        data.Province = BusinessDataValidator.NormalizeOptional(data.Province);
        data.Address = BusinessDataValidator.NormalizeOptional(data.Address);
        data.Phone = BusinessDataValidator.NormalizeOptional(data.Phone);
        data.Email = string.IsNullOrWhiteSpace(data.Email)
            ? string.Empty
            : BusinessDataValidator.NormalizeEmail(data.Email, "Email nhà cung cấp không được để trống.", "Email nhà cung cấp không hợp lệ.");

        return data;
    }

    private static async Task<Customer> PrepareCustomerAsync(Customer data, bool isUpdate)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (isUpdate)
            BusinessDataValidator.Ensure(data.CustomerID > 0, "Khách hàng không hợp lệ.");

        data.CustomerName = BusinessDataValidator.RequireText(data.CustomerName, "Tên khách hàng không được để trống.");
        data.ContactName = string.IsNullOrWhiteSpace(data.ContactName)
            ? data.CustomerName
            : data.ContactName.Trim();
        data.Email = BusinessDataValidator.NormalizeEmail(data.Email, "Email khách hàng không được để trống.", "Email khách hàng không hợp lệ.");
        data.Province = BusinessDataValidator.NormalizeOptional(data.Province);
        data.Address = BusinessDataValidator.NormalizeOptional(data.Address);
        data.Phone = BusinessDataValidator.NormalizeOptional(data.Phone);

        bool isValidEmail = await customerDB.ValidateEmailAsync(data.Email, data.CustomerID);
        if (!isValidEmail)
            throw new ArgumentException("Email khách hàng đã được sử dụng.");

        return data;
    }

    private static Shipper PrepareShipper(Shipper data, bool isUpdate)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (isUpdate)
            BusinessDataValidator.Ensure(data.ShipperID > 0, "Người giao hàng không hợp lệ.");

        data.ShipperName = BusinessDataValidator.RequireText(data.ShipperName, "Tên người giao hàng không được để trống.");
        data.Phone = BusinessDataValidator.NormalizeOptional(data.Phone);

        return data;
    }
}
