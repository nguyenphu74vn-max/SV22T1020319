namespace SV22T1020319.Models.Sales
{
    /// <summary>
    /// Mở rộng các phương thức cho enum OrderStatusEnum
    /// </summary>
    public static class OrderStatusExtensions
    {
        /// <summary>
        /// Lấy chuỗi mô tả cho từng trạng thái của đơn hàng
        /// </summary>
        /// <param name="status"></param>
        /// <returns></returns>
        public static string GetDescription(this OrderStatusEnum status)
        {
            return status switch
            {
                OrderStatusEnum.Rejected => "Đơn hàng bị từ chối",
                OrderStatusEnum.Cancelled => "Đơn hàng đã bị hủy",
                OrderStatusEnum.New => "Đơn hàng vừa tạo",
                OrderStatusEnum.Accepted => "Đơn hàng đã được duyệt",
                OrderStatusEnum.Shipping => "Đơn hàng đang được vận chuyển",
                OrderStatusEnum.Completed => "Đơn hàng đã hoàn tất",
                _ => "Không xác định"
            };
        }

        /// <summary>
        /// Khách hàng có thể hủy đơn khi đơn mới tạo hoặc đã được duyệt nhưng chưa giao.
        /// </summary>
        public static bool CanCustomerCancel(this OrderStatusEnum status)
        {
            return status == OrderStatusEnum.New || status == OrderStatusEnum.Accepted;
        }

        /// <summary>
        /// Lớp CSS hiển thị trạng thái đơn hàng trên giao diện Shop.
        /// </summary>
        public static string GetCssClass(this OrderStatusEnum status)
        {
            return status switch
            {
                OrderStatusEnum.New => "order-status-pill order-status-pill--new",
                OrderStatusEnum.Accepted => "order-status-pill order-status-pill--accepted",
                OrderStatusEnum.Shipping => "order-status-pill order-status-pill--shipping",
                OrderStatusEnum.Completed => "order-status-pill order-status-pill--completed",
                OrderStatusEnum.Rejected => "order-status-pill order-status-pill--rejected",
                OrderStatusEnum.Cancelled => "order-status-pill order-status-pill--cancelled",
                _ => "order-status-pill order-status-pill--muted"
            };
        }
    }
}
