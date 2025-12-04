using MessageLibraryWolverineDemo.Data;
using MessageLibraryWolverineDemo.Models;
using MessageLibraryWolverineDemo.Services;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace MessageLibraryWolverineDemo.Handlers
{
    public class BasicWolverineHandler
    {
        public async Task<OrderCreatedEvent> Handle(CreateOrderCommand command, OrderDbContext db, ILogger<BasicWolverineHandler> logger, IClock clock)
        {
            logger.LogInformation("BasicWolverine handler: Creating order {OrderId}", command.OrderId);

            if (command.Items == null || !command.Items.Any())
            {
                throw new InvalidOperationException("Order items cannot be null or empty");
            }

            var order = new Order
            {
                OrderId = command.OrderId,
                CustomerId = command.CustomerId,
                TotalAmount = command.TotalAmount,
                Status = OrderStatus.Pending,
                CustomerNote = command.CustomerNote,
                CreatedAt = clock.UtcNow,
                Items = command.Items.Select(item => new OrderItem
                {
                    OrderItemId = Guid.NewGuid(),
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                }).ToList()
            };

            db.Orders.Add(order);
            await db.SaveChangesAsync();

            logger.LogInformation("BasicWolverine handler: Order {OrderId} created successfully", command.OrderId);

            return new OrderCreatedEvent
            {
                OrderId = order.OrderId,
                CustomerId = order.CustomerId,
                CreatedAt = order.CreatedAt,
                TotalAmount = order.TotalAmount,
                ItemCount = order.Items.Count,
                CustomerNote = order.CustomerNote
            };
        }

        public async Task Handle(ProcessOrderCommand command, OrderDbContext db, ILogger<BasicWolverineHandler> logger)
        {
            logger.LogInformation("BasicWolverine handler: Processing order {OrderId}", command.OrderId);

            var order = await db.Orders.FindAsync(command.OrderId);
            if (order == null)
            {
                throw new ArgumentException($"Order {command.OrderId} not found");
            }

            if (order.Status != OrderStatus.Pending)
            {
                throw new InvalidOperationException($"Order {command.OrderId} is not in Pending status");
            }

            order.Status = OrderStatus.Processing;
            await db.SaveChangesAsync();

            await Task.Delay(1000); // Simulate processing

            order.Status = OrderStatus.Completed;
            await db.SaveChangesAsync();

            logger.LogInformation("BasicWolverine handler: Order {OrderId} processed successfully", command.OrderId);
        }

        public async Task Handle(CancelOrderCommand command, OrderDbContext db, ILogger<BasicWolverineHandler> logger)
        {
            logger.LogInformation("BasicWolverine handler: Cancelling order {OrderId}", command.OrderId);

            var order = await db.Orders.FindAsync(command.OrderId);
            if (order == null)
            {
                throw new ArgumentException($"Order {command.OrderId} not found");
            }

            order.Status = OrderStatus.Cancelled;
            await db.SaveChangesAsync();

            logger.LogInformation("BasicWolverine handler: Order {OrderId} cancelled successfully", command.OrderId);
        }

        public void Handle(OrderCreatedEvent @event, ILogger<BasicWolverineHandler> logger)
        {
            logger.LogInformation("BasicWolverine event handler: OrderCreatedEvent received - OrderId: {OrderId}, Items: {ItemCount}",
                @event.OrderId, @event.ItemCount);
        }

        public void Handle(OrderProcessedEvent @event, ILogger<BasicWolverineHandler> logger)
        {
            logger.LogInformation("BasicWolverine event handler: OrderProcessedEvent received - OrderId: {OrderId}",
                @event.OrderId);
        }

        public void Handle(OrderCancelledEvent @event, ILogger<BasicWolverineHandler> logger)
        {
            logger.LogInformation("BasicWolverine event handler: OrderCancelledEvent received - OrderId: {OrderId}",
                @event.OrderId);
        }
    }
}