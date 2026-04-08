using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020319.DataLayers.Interfaces;
using SV22T1020319.Models.Common;
using SV22T1020319.Models.Partner;
using SV22T1020319.Models.Security;

namespace SV22T1020319.DataLayers.SQLServer
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        public async Task<int> AddAsync(Customer data)
        {
            using var connection = GetConnection();

            string sql = @"
                INSERT INTO Customers
                (CustomerName, ContactName, Province, Address, Phone, Email, IsLocked)
                VALUES
                (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @IsLocked);

                SELECT CAST(SCOPE_IDENTITY() AS INT);
            ";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Thêm mới khách hàng kèm mật khẩu trực tiếp vào bảng Customers.
        /// </summary>
        public async Task<int> AddAsync(Customer data, string password)
        {
            using var connection = GetConnection();

            string sql = @"
                INSERT INTO Customers
                (CustomerName, ContactName, Province, Address, Phone, Email, [Password], IsLocked)
                VALUES
                (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @Password, @IsLocked);

                SELECT CAST(SCOPE_IDENTITY() AS INT);
            ";

            return await connection.ExecuteScalarAsync<int>(sql, new
            {
                data.CustomerName,
                data.ContactName,
                data.Province,
                data.Address,
                data.Phone,
                Email = NormalizeEmail(data.Email),
                Password = password,
                IsLocked = data.IsLocked
            });
        }

        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = GetConnection();

            string sql = @"
                UPDATE Customers
                SET CustomerName = @CustomerName,
                    ContactName = @ContactName,
                    Province = @Province,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email,
                    IsLocked = @IsLocked
                WHERE CustomerID = @CustomerID
            ";

            int rows = await connection.ExecuteAsync(sql, new
            {
                data.CustomerID,
                data.CustomerName,
                data.ContactName,
                data.Province,
                data.Address,
                data.Phone,
                Email = NormalizeEmail(data.Email),
                data.IsLocked
            });
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = GetConnection();

            string sql = "DELETE FROM Customers WHERE CustomerID = @id";

            int rows = await connection.ExecuteAsync(sql, new { id });
            return rows > 0;
        }

        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = GetConnection();

            string sql = "SELECT * FROM Customers WHERE CustomerID = @id";

            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { id });
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = GetConnection();

            string sql = @"
                SELECT COUNT(*)
                FROM Orders
                WHERE CustomerID = @id
            ";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { id });
            return count > 0;
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = GetConnection();

            string sql = @"
                SELECT COUNT(*)
                FROM Customers
                WHERE LOWER(LTRIM(RTRIM(ISNULL(Email, '')))) = @email
                  AND CustomerID <> @id
            ";

            int count = await connection.ExecuteScalarAsync<int>(sql, new
            {
                email = NormalizeEmail(email),
                id
            });

            return count == 0;
        }

        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = GetConnection();

            var result = new PagedResult<Customer>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string searchValue = input.SearchValue ?? string.Empty;

            string countSql = @"
                SELECT COUNT(*)
                FROM Customers
                WHERE CustomerName LIKE @SearchValue
                   OR ContactName LIKE @SearchValue
                   OR Email LIKE @SearchValue
            ";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, new
            {
                SearchValue = $"%{searchValue}%"
            });

            string dataSql = @"
                SELECT *
                FROM Customers
                WHERE CustomerName LIKE @SearchValue
                   OR ContactName LIKE @SearchValue
                   OR Email LIKE @SearchValue
                ORDER BY CustomerName
            ";
            if (input.PageSize > 0)
            {
                dataSql += @"
                    OFFSET @Offset ROWS
                    FETCH NEXT @PageSize ROWS ONLY
                ";
            }

            var data = await connection.QueryAsync<Customer>(dataSql, new
            {
                SearchValue = $"%{searchValue}%",
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            result.DataItems = data.ToList();

            return result;
        }

        /// <summary>
        /// Xác thực customer trực tiếp từ bảng Customers bằng Email + Password.
        /// </summary>
        public async Task<UserAccount?> AuthorizeCustomerAsync(string email, string password)
        {
            using var connection = GetConnection();

            string sql = @"
                SELECT TOP (1)
                    CAST(CustomerID AS nvarchar(50)) AS UserId,
                    LOWER(LTRIM(RTRIM(ISNULL(Email, '')))) AS UserName,
                    CustomerName AS DisplayName,
                    LOWER(LTRIM(RTRIM(ISNULL(Email, '')))) AS Email,
                    N'nophoto.png' AS Photo,
                    N'customer' AS RoleNames
                FROM Customers
                WHERE LOWER(LTRIM(RTRIM(ISNULL(Email, '')))) = @email
                  AND [Password] = @password
                  AND ISNULL(IsLocked, 0) = 0
            ";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new
            {
                email = NormalizeEmail(email),
                password
            });
        }

        /// <summary>
        /// Đổi mật khẩu customer theo email.
        /// </summary>
        public async Task<bool> ChangePasswordAsync(string email, string password)
        {
            using var connection = GetConnection();

            string sql = @"
                UPDATE Customers
                SET [Password] = @password
                WHERE LOWER(LTRIM(RTRIM(ISNULL(Email, '')))) = @email
            ";

            int rows = await connection.ExecuteAsync(sql, new
            {
                email = NormalizeEmail(email),
                password
            });

            return rows > 0;
        }

        private static string NormalizeEmail(string? email)
        {
            return (email ?? string.Empty).Trim().ToLower();
        }
    }
}
