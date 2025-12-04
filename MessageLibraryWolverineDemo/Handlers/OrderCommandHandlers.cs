using MessageLibraryWolverineDemo.Data;
using MessageLibraryWolverineDemo.Models;
using MessageLibraryWolverineDemo.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MessageLibraryWolverineDemo.Handlers
{
    public static class OrderCommandHandlers
    {
        public static async Task<OrderCreatedEvent> Handle(
            CreateOrderCommand command,
            OrderDbContext db,
            ILogger<CreateOrderCommand> logger,
            IClock clock,
            IServiceProvider serviceProvider
            )
        {
            try
            {
                // Log message processing start
                var messageLogger = serviceProvider.GetService<MessageLoggingService>();
                if (messageLogger != null)
                {
                    await messageLogger.LogMessageStartAsync(
                        nameof(CreateOrderCommand),
                        command.OrderId.ToString(),
                        command.OrderId.ToString()
                    );
                }

                logger.LogInformation(
                    "Creating order {OrderId} for customer {CustomerId} with {ItemCount} items",
                    command.OrderId, command.CustomerId, command.Items.Count);

                if (command.Items == null || !command.Items.Any())
                {
                    throw new InvalidOperationException("Order items cannot be null or empty");
                }

                var items = command.Items ?? Enumerable.Empty<OrderItemRequest>();

                var calculatedTotal = items
                    .Where(item => item != null)
                    .Sum(item => item.Quantity * item.UnitPrice);

                if (Math.Abs(command.TotalAmount - calculatedTotal) > 0.01m)
                {
                    throw new InvalidOperationException(
                        $"Total amount mismatch: expected {calculatedTotal}, got {command.TotalAmount}");
                }

                var validationErrors = new List<string>();
                foreach (var item in items)
                {
                    if (item == null)
                    {
                        validationErrors.Add("Order item cannot be null");
                        continue;
                    }

                    if (!item.IsValid())
                    {
                        validationErrors.AddRange(item.Validate());
                    }
                }

                if (validationErrors.Any())
                {
                    throw new InvalidOperationException(
                        $"Invalid order items: {string.Join(", ", validationErrors)}");
                }

                var order = new Order
                {
                    OrderId = command.OrderId,
                    CustomerId = command.CustomerId,
                    TotalAmount = command.TotalAmount,
                    Status = OrderStatus.Pending,
                    CustomerNote = command.CustomerNote,
                    CreatedAt = clock.UtcNow,
                    Items = items.Select((item, index) => new OrderItem
                    {
                        OrderItemId = Guid.NewGuid(),
                        ProductName = item!.ProductName,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice
                    }).ToList()
                };

                db.Orders.Add(order);
                await db.SaveChangesAsync();

                logger.LogInformation("Order {OrderId} created successfully", command.OrderId);

                // Log successful completion
                if (messageLogger != null)
                {
                    await messageLogger.LogMessageCompleteAsync(command.OrderId.ToString(), true);
                }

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
            catch (Exception ex)
            {
                // Log error completion
                var messageLogger = serviceProvider.GetService<MessageLoggingService>();
                if (messageLogger != null)
                {
                    await messageLogger.LogMessageCompleteAsync(
                        command.OrderId.ToString(),
                        false,
                        ex.Message
                    );
                }
                throw;
            }
        }

        public static async Task<OrderCreatedEvent[]> Handle(
            CreateOrderCommand[] commands,
            OrderDbContext context,
            ILogger<CreateOrderCommand[]> loggers,
            IClock clock,
            IServiceProvider serviceProvider)
        {
            loggers.LogInformation(
            "Processing batch of {Count} orders", commands.Length);

            var tasks = commands.Select(async cmd =>
            {
                var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
                var commandLogger = loggerFactory.CreateLogger<CreateOrderCommand>();

                return await Handle(cmd, context, commandLogger, clock, serviceProvider);
            });

            return await Task.WhenAll(tasks);
        }

        public static async Task<OrderProcessedEvent> Handle(
            ProcessOrderCommand command,
            OrderDbContext db,
            ILogger<ProcessOrderCommand> logger,
            IClock clock,
            IServiceProvider serviceProvider)
        {
            try
            {
                // Log message processing start
                var messageLogger = serviceProvider.GetService<MessageLoggingService>();
                if (messageLogger != null)
                {
                    await messageLogger.LogMessageStartAsync(
                        nameof(ProcessOrderCommand),
                        command.OrderId.ToString(),
                        command.OrderId.ToString()
                    );
                }

                logger.LogInformation("Processing order {OrderId}", command.OrderId);

                var startTime = clock.UtcNow;
                var order = await db.Orders
                    .Include(o => o.Items)
                    .FirstOrDefaultAsync(o => o.OrderId == command.OrderId);

                if (order == null)
                    throw new ArgumentException($"Order {command.OrderId} not found");

                if (order.Status != OrderStatus.Pending)
                    throw new InvalidOperationException($"Order {command.OrderId} is already {order.Status}");

                order.Status = OrderStatus.Processing;
                order.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();

                await Task.Delay(TimeSpan.FromSeconds(1));

                order.Status = OrderStatus.Completed;
                order.UpdatedAt = clock.UtcNow;
                await db.SaveChangesAsync();

                var endTime = clock.UtcNow;

                logger.LogInformation(
                "Order {OrderId} processed successfully in {Duration}ms",
                command.OrderId, (endTime - startTime).TotalMilliseconds);

                // Log successful completion
                if (messageLogger != null)
                {
                    await messageLogger.LogMessageCompleteAsync(command.OrderId.ToString(), true);
                }

                return new OrderProcessedEvent
                {
                    OrderId = order.OrderId,
                    ProcessedAt = endTime,
                    ProcessedBy = command.ProcessedBy ?? "System",
                    ProcessingDuration = endTime - startTime
                };
            }
            catch (Exception ex)
            {
                // Log error completion
                var messageLogger = serviceProvider.GetService<MessageLoggingService>();
                if (messageLogger != null)
                {
                    await messageLogger.LogMessageCompleteAsync(
                        command.OrderId.ToString(),
                        false,
                        ex.Message
                    );
                }
                throw;
            }
        }

    public static async Task<OrderCancelledEvent> Handle(
        CancelOrderCommand command,
        OrderDbContext db,
        ILogger<CancelOrderCommand> logger,
        IServiceProvider serviceProvider)
        {
            try
            {
                // Log message processing start
                var messageLogger = serviceProvider.GetService<MessageLoggingService>();
                if (messageLogger != null)
                {
                    await messageLogger.LogMessageStartAsync(
                        nameof(CancelOrderCommand),
                        command.OrderId.ToString(),
                        command.OrderId.ToString()
                    );
                }

                logger.LogInformation("Cancelling order {OrderId}. Reason: {Reason}", command.OrderId, command.Reason);

                var order = await db.Orders
                    .FindAsync(command.OrderId);

                if (order == null)
                    throw new ArgumentException($"Order {command.OrderId} not found");

                if (order.Status == OrderStatus.Completed || order.Status == OrderStatus.Cancelled)
                    throw new InvalidOperationException($"Order {command.OrderId} is already cancelled");

                order.Status = OrderStatus.Cancelled;
                order.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();

                logger.LogInformation("Order {OrderId} cancelled successfully", command.OrderId);

                // Log successful completion
                if (messageLogger != null)
                {
                    await messageLogger.LogMessageCompleteAsync(command.OrderId.ToString(), true);
                }

                return new OrderCancelledEvent
                {
                    OrderId = order.OrderId,
                    Reason = command.Reason,
                    CancelledBy = command.CancelledBy,
                    CancelledAt = DateTime.UtcNow,
                    RefundAmount = order.TotalAmount
                };
            }
            catch (Exception ex)
            {
                // Log error completion
                var messageLogger = serviceProvider.GetService<MessageLoggingService>();
                if (messageLogger != null)
                {
                    await messageLogger.LogMessageCompleteAsync(
                        command.OrderId.ToString(),
                        false,
                        ex.Message
                    );
                }
                throw;
            }
        }
    }
}
