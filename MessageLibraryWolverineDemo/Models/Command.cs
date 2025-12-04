namespace MessageLibraryWolverineDemo.Models
{
    public record CreateOrderCommand
    {
        public Guid OrderId { get; init; }
        public Guid CustomerId { get; init; }
        public List<OrderItemRequest> Items { get; init; } = new();
        public decimal TotalAmount { get; init; }
        public string? CustomerNote { get; init; }
        public DateTime RequestedAt { get; init; } = DateTime.UtcNow;
    }

    public record ProcessOrderCommand
    {
        public Guid OrderId { get; init; }
        public string? ProcessedBy { get; init; }
        public DateTime RequestedAt { get; init; } = DateTime.UtcNow;
    }

    public record CancelOrderCommand
    {
        public Guid OrderId { get; init; }
        public string Reason { get; init; } = string.Empty;
        public string CancelledBy { get; init; } = string.Empty;
        public DateTime RequestedAt { get; init; } = DateTime.UtcNow;
    }

    public record UpdateOrderStatusCommand
    {
        public Guid OrderId { get; init; }
        public OrderStatus NewStatus { get; init; }
        public string? Notes { get; init; }
        public DateTime RequestedAt { get; init; } = DateTime.UtcNow;
    }

    public record OrderCreatedEvent
    {
        public Guid OrderId { get; init; }
        public Guid CustomerId { get; init; }
        public DateTime CreatedAt { get; init; }
        public decimal TotalAmount { get; init; }
        public int ItemCount { get; init; }
        public string? CustomerNote { get; init; }
    }

    public record OrderProcessedEvent
    {
        public Guid OrderId { get; init; }
        public DateTime ProcessedAt { get; init; }
        public string? ProcessedBy { get; init; }
        public TimeSpan ProcessingDuration { get; init; }
    }

    public record OrderCancelledEvent
    {
        public Guid OrderId { get; init; }
        public string Reason { get; init; } = string.Empty;
        public string CancelledBy { get; init; } = string.Empty;
        public DateTime CancelledAt { get; init; }
        public decimal RefundAmount { get; init; }
    }

    public record OrderStatusChangedEvent
    {
        public Guid OrderId { get; init; }
        public OrderStatus OldStatus { get; init; }
        public OrderStatus NewStatus { get; init; }
        public DateTime ChangedAt { get; init; }
        public string? Notes { get; init; }
    }

    public record OrderCompletedIntegrationEvent
    {
        public Guid OrderId { get; init; }
        public Guid CustomerId { get; init; }
        public decimal TotalAmount { get; init; }
        public DateTime CompletedAt { get; init; }
        public List<OrderItemDto> Items { get; init; } = new();
    }

    public record OrderItemDto
    {
        public string ProductName { get; init; } = string.Empty;
        public int Quantity { get; init; }
        public decimal UnitPrice { get; init; }
    }

    public record GetOrderByIdQuery
    {
        public Guid OrderId { get; init; }
    }

    public record GetOrdersByCustomerQuery
    {
        public Guid CustomerId { get; init; }
        public DateTime? FromDate { get; init; }
        public DateTime? ToDate { get; init; }
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 20;
    }
}
