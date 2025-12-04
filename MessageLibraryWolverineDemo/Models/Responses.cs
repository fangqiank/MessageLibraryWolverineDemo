namespace MessageLibraryWolverineDemo.Models
{
    public record ProcessOrderRequest
    {
        public string? ProcessedBy { get; init; }
    }

    public record CancelOrderRequest
    {
        public string Reason { get; init; } = string.Empty;
        public string? CancelledBy { get; init; }
    }
    public record CreateOrderRequest
    {
        public Guid CustomerId { get; init; }
        public List<OrderItemRequest> Items { get; init; } = new();
        public string? CustomerNote { get; init; }
    }

    public record OrderItemRequest
    {
        public string ProductName { get; init; } = string.Empty;
        public int Quantity { get; init; }
        public decimal UnitPrice { get; init; }
        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(ProductName)
                && ProductName.Length <= 200
                && Quantity > 0
                && Quantity <= 1000  // 合理限制
                && UnitPrice >= 0
                && UnitPrice <= 1000000;  // 防止溢出
        }

        public IEnumerable<string> Validate()
        {
            if (string.IsNullOrWhiteSpace(ProductName))
                yield return "Product name is required";

            if (ProductName.Length > 200)
                yield return "Product name cannot exceed 200 characters";

            if (Quantity <= 0)
                yield return "Quantity must be greater than 0";

            if (Quantity > 1000)
                yield return "Quantity cannot exceed 1000";

            if (UnitPrice < 0)
                yield return "Unit price cannot be negative";

            if (UnitPrice > 1000000)
                yield return "Unit price is too high";
        }
    }
    public record OrderResponse
    {
        public Guid OrderId { get; init; }
        public Guid CustomerId { get; init; }
        public DateTime CreatedAt { get; init; }
        public decimal TotalAmount { get; init; }
        public OrderStatus Status { get; init; }
        public string? CustomerNote { get; init; }
        public List<OrderItemResponse> Items { get; init; } = new();

        // 映射方法
        public static OrderResponse FromOrder(Order order)
        {
            return new OrderResponse
            {
                OrderId = order.OrderId,
                CustomerId = order.CustomerId,
                CreatedAt = order.CreatedAt,
                TotalAmount = order.TotalAmount,
                Status = order.Status,
                CustomerNote = order.CustomerNote,
                Items = order.Items.Select(OrderItemResponse.FromOrderItem).ToList()
            };
        }
    }

    public record OrderItemResponse
    {
        public Guid OrderItemId { get; init; }
        public string ProductName { get; init; } = string.Empty;
        public int Quantity { get; init; }
        public decimal UnitPrice { get; init; }
        public decimal LineTotal => Quantity * UnitPrice;

        // 映射方法
        public static OrderItemResponse FromOrderItem(OrderItem item)
        {
            return new OrderItemResponse
            {
                OrderItemId = item.OrderItemId,
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            };
        }
    }
    // 列表响应
    public record OrdersListResponse
    {
        public List<OrderResponse> Orders { get; init; } = new();
        public int TotalCount { get; init; }
        public int Page { get; init; }
        public int PageSize { get; init; }
    }

    // 统计响应
    public record OrderStatsResponse
    {
        public int TotalOrders { get; init; }
        public decimal TotalRevenue { get; init; }
        public int PendingOrders { get; init; }
        public int CompletedOrders { get; init; }
        public Dictionary<string, int> ItemsByProduct { get; init; } = new();
    }
}
