using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020319.DataLayers.Interfaces;
using SV22T1020319.Models.Common;
using SV22T1020319.Models.Sales;
using System.Data;

namespace SV22T1020319.DataLayers.SQLServer
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string connectionString;

        public OrderRepository(string connectionString)
        {
            this.connectionString = connectionString;
        }

        private IDbConnection OpenConnection()
        {
            IDbConnection connection = new SqlConnection(connectionString);
            connection.Open();
            return connection;
        }

        public async Task<PagedResult<OrderSearchInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = OpenConnection();

            var sql = @"
                SELECT COUNT(*)
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                WHERE (@status = 0 OR o.Status = @status)
                  AND (@dateFrom IS NULL OR CAST(o.OrderTime AS date) >= @dateFrom)
                  AND (@dateTo IS NULL OR CAST(o.OrderTime AS date) <= @dateTo)
                  AND (CAST(o.OrderID AS nvarchar(20)) LIKE @searchValue OR c.CustomerName LIKE @searchValue);

                SELECT o.OrderID,
                       o.CustomerID,
                       o.OrderTime,
                       o.DeliveryProvince,
                       o.DeliveryAddress,
                       o.EmployeeID,
                       o.AcceptTime,
                       o.ShipperID,
                       o.ShippedTime,
                       o.FinishedTime,
                       o.Status,
                       ISNULL(c.CustomerName, N'') AS CustomerName,
                       ISNULL(c.Phone, N'') AS CustomerPhone,
                       ISNULL(e.FullName, N'') AS EmployeeName,
                       ISNULL(SUM(d.Quantity * d.SalePrice), 0) AS SumOfPrice
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN OrderDetails d ON o.OrderID = d.OrderID
                WHERE (@status = 0 OR o.Status = @status)
                  AND (@dateFrom IS NULL OR CAST(o.OrderTime AS date) >= @dateFrom)
                  AND (@dateTo IS NULL OR CAST(o.OrderTime AS date) <= @dateTo)
                  AND (CAST(o.OrderID AS nvarchar(20)) LIKE @searchValue OR c.CustomerName LIKE @searchValue)
                GROUP BY o.OrderID, o.CustomerID, o.OrderTime, o.DeliveryProvince, o.DeliveryAddress,
                         o.EmployeeID, o.AcceptTime, o.ShipperID, o.ShippedTime, o.FinishedTime, o.Status,
                         c.CustomerName, c.Phone, e.FullName
                ORDER BY o.OrderTime DESC
                OFFSET (@page - 1) * @pageSize ROWS
                FETCH NEXT @pageSize ROWS ONLY";

            using var multi = await connection.QueryMultipleAsync(sql, new
            {
                page = input.Page,
                pageSize = input.PageSize,
                status = (int)input.Status,
                dateFrom = input.DateFrom?.Date,
                dateTo = input.DateTo?.Date,
                searchValue = "%" + (input.SearchValue ?? string.Empty) + "%"
            });

            int rowCount = multi.Read<int>().Single();
            var data = multi.Read<OrderSearchInfo>().ToList();

            return new PagedResult<OrderSearchInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data
            };
        }

        public async Task<PagedResult<OrderSearchInfo>> ListByCustomerAsync(int customerID, OrderSearchInput input)
        {
            using var connection = OpenConnection();

            var sql = @"
                SELECT COUNT(*)
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                WHERE o.CustomerID = @customerID
                  AND (@status = 0 OR o.Status = @status)
                  AND (@dateFrom IS NULL OR CAST(o.OrderTime AS date) >= @dateFrom)
                  AND (@dateTo IS NULL OR CAST(o.OrderTime AS date) <= @dateTo)
                  AND (CAST(o.OrderID AS nvarchar(20)) LIKE @searchValue OR c.CustomerName LIKE @searchValue);

                SELECT o.OrderID,
                       o.CustomerID,
                       o.OrderTime,
                       o.DeliveryProvince,
                       o.DeliveryAddress,
                       o.EmployeeID,
                       o.AcceptTime,
                       o.ShipperID,
                       o.ShippedTime,
                       o.FinishedTime,
                       o.Status,
                       ISNULL(c.CustomerName, N'') AS CustomerName,
                       ISNULL(c.Phone, N'') AS CustomerPhone,
                       ISNULL(e.FullName, N'') AS EmployeeName,
                       ISNULL(SUM(d.Quantity * d.SalePrice), 0) AS SumOfPrice
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN OrderDetails d ON o.OrderID = d.OrderID
                WHERE o.CustomerID = @customerID
                  AND (@status = 0 OR o.Status = @status)
                  AND (@dateFrom IS NULL OR CAST(o.OrderTime AS date) >= @dateFrom)
                  AND (@dateTo IS NULL OR CAST(o.OrderTime AS date) <= @dateTo)
                  AND (CAST(o.OrderID AS nvarchar(20)) LIKE @searchValue OR c.CustomerName LIKE @searchValue)
                GROUP BY o.OrderID, o.CustomerID, o.OrderTime, o.DeliveryProvince, o.DeliveryAddress,
                         o.EmployeeID, o.AcceptTime, o.ShipperID, o.ShippedTime, o.FinishedTime, o.Status,
                         c.CustomerName, c.Phone, e.FullName
                ORDER BY o.OrderTime DESC
                OFFSET (@page - 1) * @pageSize ROWS
                FETCH NEXT @pageSize ROWS ONLY";

            using var multi = await connection.QueryMultipleAsync(sql, new
            {
                customerID,
                page = input.Page,
                pageSize = input.PageSize,
                status = (int)input.Status,
                dateFrom = input.DateFrom?.Date,
                dateTo = input.DateTo?.Date,
                searchValue = "%" + (input.SearchValue ?? string.Empty) + "%"
            });

            int rowCount = multi.Read<int>().Single();
            var data = multi.Read<OrderSearchInfo>().ToList();

            return new PagedResult<OrderSearchInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data
            };
        }

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = OpenConnection();
            var sql = @"SELECT o.*,
                               c.CustomerName, c.ContactName as CustomerContactName, c.Address as CustomerAddress, c.Phone as CustomerPhone, c.Email as CustomerEmail,
                               e.FullName as EmployeeName,
                               s.ShipperName, s.Phone as ShipperPhone
                        FROM Orders o
                        LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                        LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                        LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                        WHERE o.OrderID = @orderID";
            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID });
        }

        public async Task<OrderViewInfo?> GetByCustomerAsync(int customerID, int orderID)
        {
            using var connection = OpenConnection();
            var sql = @"SELECT o.*,
                               c.CustomerName, c.ContactName as CustomerContactName, c.Address as CustomerAddress, c.Phone as CustomerPhone, c.Email as CustomerEmail,
                               e.FullName as EmployeeName,
                               s.ShipperName, s.Phone as ShipperPhone
                        FROM Orders o
                        LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                        LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                        LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                        WHERE o.OrderID = @orderID AND o.CustomerID = @customerID";

            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { customerID, orderID });
        }

        public async Task<int> AddAsync(Order data)
        {
            using var connection = OpenConnection();
            var sql = @"INSERT INTO Orders
                        (CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, Status)
                        VALUES
                        (@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress, @Status);
                        SELECT CAST(SCOPE_IDENTITY() as int);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = OpenConnection();
            var sql = @"UPDATE Orders
                        SET CustomerID = @CustomerID,
                            DeliveryProvince = @DeliveryProvince,
                            DeliveryAddress = @DeliveryAddress,
                            EmployeeID = @EmployeeID,
                            AcceptTime = @AcceptTime,
                            ShipperID = @ShipperID,
                            ShippedTime = @ShippedTime,
                            FinishedTime = @FinishedTime,
                            Status = @Status
                        WHERE OrderID = @OrderID";

            int result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = OpenConnection();
            var sql = @"DELETE FROM OrderDetails WHERE OrderID = @orderID;
                        DELETE FROM Orders WHERE OrderID = @orderID;";
            int result = await connection.ExecuteAsync(sql, new { orderID });
            return result > 0;
        }

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = OpenConnection();
            var sql = @"SELECT d.OrderID, d.ProductID, p.ProductName, p.Unit, p.Photo,
                               d.Quantity, d.SalePrice
                        FROM OrderDetails d
                        JOIN Products p ON d.ProductID = p.ProductID
                        WHERE d.OrderID = @orderID";

            return (await connection.QueryAsync<OrderDetailViewInfo>(sql, new { orderID })).ToList();
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = OpenConnection();
            var sql = @"SELECT d.OrderID, d.ProductID, p.ProductName, p.Unit, p.Photo,
                               d.Quantity, d.SalePrice
                        FROM OrderDetails d
                        JOIN Products p ON d.ProductID = p.ProductID
                        WHERE d.OrderID = @orderID AND d.ProductID = @productID";

            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql, new { orderID, productID });
        }

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = OpenConnection();
            var sql = @"INSERT INTO OrderDetails
                        (OrderID, ProductID, Quantity, SalePrice)
                        VALUES
                        (@OrderID, @ProductID, @Quantity, @SalePrice)";

            int result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = OpenConnection();
            var sql = @"UPDATE OrderDetails
                        SET Quantity = @Quantity,
                            SalePrice = @SalePrice
                        WHERE OrderID = @OrderID AND ProductID = @ProductID";

            int result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = OpenConnection();
            var sql = @"DELETE FROM OrderDetails
                        WHERE OrderID = @orderID AND ProductID = @productID";

            int result = await connection.ExecuteAsync(sql, new { orderID, productID });
            return result > 0;
        }
    }
}
