using MessageLibraryWolverineDemo.Data;
using MessageLibraryWolverineDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace MessageLibraryWolverineDemo.Services
{
    public class SeedDataService(
        OrderDbContext context,
        ILogger<SeedDataService> logger,
        IClock clock
        )
    {
        public async Task SeedAsync(
            bool forceReset = false,
            bool seedAll = true,
            bool includeTestCustomers = true,
            bool includeTestProducts = true,
            string? notes = null)
        {
            logger.LogInformation("Starting database seeding... Notes: {Notes}", notes);

            if (forceReset)
            {
                logger.LogWarning("Force reset requested. Deleting all data...");
                await DeleteAllDataAsync();
            }

            await SeedCustomersAsync();
            await SeedProductsAsync();
            await SeedOrdersAsync();

            logger.LogInformation("Database seeding completed successfully.");
        }

        private async Task SeedOrdersAsync()
        {
            if (await context.Orders.AnyAsync())
            {
                logger.LogInformation("Orders already exist, skipping order seeding.");
                return;
            }

            logger.LogInformation("Seeding sample orders...");

            var orders = new List<Order>();
            var random = new Random();
            var customers = new[]
            {
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            Guid.Parse("55555555-5555-5555-5555-555555555555")
        };

            var products = new[]
            {
            new { Name = "Laptop Pro", Price = 1299.99m },
            new { Name = "Wireless Mouse", Price = 29.99m },
            new { Name = "USB-C Cable", Price = 19.99m },
            new { Name = "Desk Lamp", Price = 49.99m },
            new { Name = "Notebook", Price = 9.99m },
            new { Name = "Coffee Mug", Price = 14.99m }
        };

            // 创建不同状态的订单
            var now = clock.UtcNow;

            // 1. 已完成订单（7天前）
            for (int i = 0; i < 15; i++)
            {
                var orderDate = now.AddDays(-random.Next(1, 30));
                var order = CreateSampleOrder(
                    customerId: customers[random.Next(customers.Length)],
                    status: OrderStatus.Completed,
                    orderDate: orderDate,
                    daysToProcess: random.Next(1, 3),
                    products: products,
                    random: random
                );
                orders.Add(order);
            }

            // 2. 处理中订单（今天）
            for (int i = 0; i < 3; i++)
            {
                var order = CreateSampleOrder(
                    customerId: customers[random.Next(customers.Length)],
                    status: OrderStatus.Processing,
                    orderDate: now.AddHours(-random.Next(1, 5)),
                    daysToProcess: null, // 仍在处理中
                    products: products,
                    random: random
                );
                orders.Add(order);
            }

            // 3. 待处理订单（今天）
            for (int i = 0; i < 2; i++)
            {
                var order = CreateSampleOrder(
                    customerId: customers[random.Next(customers.Length)],
                    status: OrderStatus.Pending,
                    orderDate: now.AddHours(-random.Next(1, 3)),
                    daysToProcess: null,
                    products: products,
                    random: random
                );
                orders.Add(order);
            }

            // 4. 已取消订单（3天前）
            for (int i = 0; i < 2; i++)
            {
                var orderDate = now.AddDays(-random.Next(3, 10));
                var order = CreateSampleOrder(
                    customerId: customers[random.Next(customers.Length)],
                    status: OrderStatus.Cancelled,
                    orderDate: orderDate,
                    daysToProcess: null,
                    products: products,
                    random: random
                );
                order.CustomerNote = "Customer requested cancellation";
                orders.Add(order);
            }

            await context.Orders.AddRangeAsync(orders);
            await context.SaveChangesAsync();

            logger.LogInformation("Seeded {Count} sample orders with various statuses.", orders.Count);
        }

        private Order CreateSampleOrder(
            Guid customerId, 
            OrderStatus status, 
            DateTime orderDate, 
            int? daysToProcess, 
            dynamic[] products, 
            Random random)
        {
            var itemCount = random.Next(1, 4);
            var selectedProducts = products
                .OrderBy(x => random.Next())
                .Take(itemCount)
                .ToList();

            var orderItems = selectedProducts.Select(p => new OrderItem
            {
                OrderItemId = Guid.NewGuid(),
                ProductName = p.Name,
                Quantity = random.Next(1, 4),
                UnitPrice = p.Price
            }).ToList();

            var totalAmount = orderItems.Sum(i => i.Quantity * i.UnitPrice);

            var order = new Order
            {
                OrderId = Guid.NewGuid(),
                CustomerId = customerId,
                CreatedAt = orderDate,
                UpdatedAt = status == OrderStatus.Pending ? null : orderDate.AddDays(daysToProcess ?? 0),
                TotalAmount = totalAmount,
                Status = status,
                CustomerNote = GetRandomCustomerNote(random),
                Items = orderItems
            };

            return order;
        }

        private string? GetRandomCustomerNote(Random random)
        {
            var notes = new[]
        {
            "Please deliver to reception",
            "Gift wrapping requested",
            "Leave at door if no answer",
            "Call before delivery",
            "Office delivery - 9am to 5pm",
            "Fragile items, handle with care",
            "Special instructions: ring doorbell twice",
            null, // 无备注
            null  // 无备注
        };

            return notes[random.Next(notes.Length)];
        }

        private async Task SeedProductsAsync()
        {
            var sampleProducts = new[]
            {
                new { Name = "Laptop Pro", Price = 1299.99m, Category = "Electronics" },
                new { Name = "Wireless Mouse", Price = 29.99m, Category = "Electronics" },
                new { Name = "USB-C Cable", Price = 19.99m, Category = "Accessories" },
                new { Name = "Desk Lamp", Price = 49.99m, Category = "Home" },
                new { Name = "Notebook", Price = 9.99m, Category = "Office" },
                new { Name = "Coffee Mug", Price = 14.99m, Category = "Home" },
                new { Name = "Backpack", Price = 79.99m, Category = "Accessories" },
                new { Name = "Webcam", Price = 89.99m, Category = "Electronics" },
                new { Name = "Keyboard", Price = 99.99m, Category = "Electronics" },
                new { Name = "Monitor", Price = 299.99m, Category = "Electronics" }
            };

            logger.LogInformation("Sample products available for seeding: {Count}", sampleProducts.Length);
        }

        public async Task<SeedDataReport> GetSeedDataReportAsync()
        {
            var totalOrders = await context.Orders.CountAsync();
            var totalItems = await context.OrderItems.CountAsync();
            var statusCounts = await context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            var recentOrders = await context.Orders
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .Select(o => new
                {
                    o.OrderId,
                    o.CreatedAt,
                    o.Status,
                    o.TotalAmount,
                    ItemCount = o.Items.Count
                })
                .ToListAsync();

            return new SeedDataReport
            {
                TotalOrders = totalOrders,
                TotalItems = totalItems,
                StatusCounts = statusCounts.ToDictionary(x => x.Status.ToString(), x => x.Count),
                RecentOrders = recentOrders,
                DatabaseName = context.Database.GetDbConnection().Database,
                SeededAt = clock.UtcNow
            };
        }

        private async Task SeedCustomersAsync()
        {
            if (await context.Orders.AnyAsync())
            {
                logger.LogInformation("Customer data already exists, skipping.");
                return;
            }

            logger.LogInformation("Seeding customer data...");
        }

        private async Task DeleteAllDataAsync()
        {
            await context.OrderItems.ExecuteDeleteAsync();
            await context.Orders.ExecuteDeleteAsync();
            await context.SaveChangesAsync();

            logger.LogInformation("All existing data deleted.");
        }
    }
}
