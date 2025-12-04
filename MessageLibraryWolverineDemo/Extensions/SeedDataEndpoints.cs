using MessageLibraryWolverineDemo.Data;
using MessageLibraryWolverineDemo.Models;
using MessageLibraryWolverineDemo.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MessageLibraryWolverineDemo.Extensions
{
    public static class SeedDataEndpoints
    {
        public static RouteGroupBuilder MapSeedDataEndpoints(this RouteGroupBuilder group)
        {
            group.MapPost("/", async (
                [FromBody] SeedDataRequest? request,
                SeedDataService seedService) =>
            {
                var forceReset = request?.ForceReset ?? false;
                var seedAll = request?.SeedAll ?? true;

                try
                {
                    await seedService.SeedAsync(forceReset, seedAll);

                    var report = await seedService.GetSeedDataReportAsync();
                    report.Message = "Database seeded successfully";

                    return Results.Ok(report);
                }
                catch (Exception ex)
                {
                    return Results.Problem(
                        title: "Seeding failed",
                        detail: ex.Message,
                        statusCode: StatusCodes.Status500InternalServerError);
                }
            })
            .WithName("SeedDatabase")
            .WithSummary("Seed the database with sample data")
            .WithDescription("Creates sample orders, customers, and products for testing");

            group.MapGet("/report", async (SeedDataService seedService) =>
            {
                var report = await seedService.GetSeedDataReportAsync();
                report.Message = "Seed data report generated";
                return Results.Ok(report);
            })
            .WithName("GetSeedDataReport")
            .WithSummary("Get current seed data statistics");

            group.MapDelete("/", async (SeedDataService seedService, OrderDbContext context) =>
            {
                var orderCount = await context.Orders.CountAsync<Order>();
                var itemCount = await context.OrderItems.CountAsync<OrderItem>();

                await seedService.SeedAsync(forceReset: true);

                return Results.Ok(new
                {
                    Message = "Database reset completed",
                    DeletedOrders = orderCount,
                    DeletedItems = itemCount,
                    NewSeedCount = await context.Orders.CountAsync<Order>()
                });
            })
            .WithName("ResetDatabase")
            .WithSummary("Reset database and re-seed with sample data")
            .RequireAuthorization(policy => policy.RequireRole("Admin"));

            group.MapGet("/sample-request", () =>
            {
                return Results.Ok(new SeedDataRequest
                {
                    ForceReset = false,
                    SeedAll = true,
                    IncludeTestCustomers = true,
                    IncludeTestProducts = true,
                    OrderCount = 25,
                    Notes = "Sample request for seeding"
                });
            })
            .WithName("GetSampleSeedRequest")
            .WithSummary("Get a sample seed request payload");

            // 添加按状态统计订单的 endpoint
            group.MapGet("/stats/by-status", async (OrderDbContext context) =>
            {
                var stats = await context.Orders
                    .GroupBy(o => o.Status)
                    .Select(g => new
                    {
                        Status = g.Key.ToString(),
                        Count = g.Count(),
                        TotalAmount = g.Sum(o => o.TotalAmount),
                        AverageAmount = g.Average(o => o.TotalAmount),
                        MinAmount = g.Min(o => o.TotalAmount),
                        MaxAmount = g.Max(o => o.TotalAmount),
                        CreatedAtEarliest = g.Min(o => o.CreatedAt),
                        CreatedAtLatest = g.Max(o => o.CreatedAt)
                    })
                    .ToListAsync();

                return Results.Ok(new
                {
                    TotalOrders = stats.Sum(s => s.Count),
                    TotalRevenue = stats.Sum(s => s.TotalAmount),
                    StatusBreakdown = stats
                });
            })
            .WithName("GetSeedDataStatsByStatus")
            .WithSummary("Get seed data statistics grouped by order status");

            // 添加按产品统计的 endpoint
            group.MapGet("/stats/by-products", async (OrderDbContext context) =>
            {
                var productStats = await context.OrderItems
                    .GroupBy(i => i.ProductName)
                    .Select(g => new
                    {
                        ProductName = g.Key,
                        TotalQuantity = g.Sum(i => i.Quantity),
                        TotalOrders = g.Select(i => i.OrderId).Distinct().Count(),
                        AverageQuantity = g.Average(i => i.Quantity),
                        TotalRevenue = g.Sum(i => i.Quantity * i.UnitPrice),
                        AverageUnitPrice = g.Average(i => i.UnitPrice),
                        FirstOrdered = context.OrderItems
                            .Where(i => i.ProductName == g.Key)
                            .OrderBy(i => i.OrderId)
                            .Select(i => i.OrderId)
                            .FirstOrDefault()
                    })
                    .OrderByDescending(p => p.TotalRevenue)
                    .ToListAsync();

                return Results.Ok(new
                {
                    TotalProducts = productStats.Count,
                    TotalQuantity = productStats.Sum(p => p.TotalQuantity),
                    TotalRevenue = productStats.Sum(p => p.TotalRevenue),
                    ProductBreakdown = productStats
                });
            })
            .WithName("GetSeedDataStatsByProducts")
            .WithSummary("Get seed data statistics grouped by products");

            // 添加按客户统计的 endpoint
            group.MapGet("/stats/by-customers", async (OrderDbContext context) =>
            {
                var customerStats = await context.Orders
                    .GroupBy(o => o.CustomerId)
                    .Select(g => new
                    {
                        CustomerId = g.Key,
                        TotalOrders = g.Count(),
                        TotalAmount = g.Sum(o => o.TotalAmount),
                        AverageOrderAmount = g.Average(o => o.TotalAmount),
                        StatusCounts = g.GroupBy(o => o.Status)
                            .ToDictionary(sc => sc.Key.ToString(), sc => sc.Count()),
                        FirstOrderDate = g.Min(o => o.CreatedAt),
                        LastOrderDate = g.Max(o => o.CreatedAt),
                        TotalItems = g.Sum(o => o.Items.Count)
                    })
                    .OrderByDescending(c => c.TotalAmount)
                    .ToListAsync();

                return Results.Ok(new
                {
                    TotalCustomers = customerStats.Count,
                    TotalOrders = customerStats.Sum(c => c.TotalOrders),
                    TotalRevenue = customerStats.Sum(c => c.TotalAmount),
                    AverageOrdersPerCustomer = customerStats.Average(c => c.TotalOrders),
                    CustomerBreakdown = customerStats
                });
            })
            .WithName("GetSeedDataStatsByCustomers")
            .WithSummary("Get seed data statistics grouped by customers");

            // 添加时间序列统计 endpoint
            group.MapGet("/stats/timeline", async (OrderDbContext context, [FromQuery] int days = 30) =>
            {
                var startDate = DateTime.UtcNow.AddDays(-days);
                var timelineStats = await context.Orders
                    .Where(o => o.CreatedAt >= startDate)
                    .GroupBy(o => o.CreatedAt.Date)
                    .Select(g => new
                    {
                        Date = g.Key,
                        OrderCount = g.Count(),
                        TotalAmount = g.Sum(o => o.TotalAmount),
                        AverageAmount = g.Average(o => o.TotalAmount),
                        StatusBreakdown = g.GroupBy(o => o.Status)
                            .ToDictionary(sc => sc.Key.ToString(), sc => sc.Count())
                    })
                    .OrderBy(t => t.Date)
                    .ToListAsync();

                return Results.Ok(new
                {
                    DateRange = new { StartDate = startDate, EndDate = DateTime.UtcNow },
                    TotalDays = timelineStats.Count,
                    TotalOrders = timelineStats.Sum(t => t.OrderCount),
                    TotalRevenue = timelineStats.Sum(t => t.TotalAmount),
                    DailyAverage = new
                    {
                        Orders = timelineStats.Average(t => t.OrderCount),
                        Revenue = timelineStats.Average(t => t.TotalAmount)
                    },
                    Timeline = timelineStats
                });
            })
            .WithName("GetSeedDataTimeline")
            .WithSummary("Get seed data statistics over time");

            // 添加按订单状态分页获取订单的 endpoint
            group.MapGet("/orders/{status}", async (
                OrderStatus status,
                OrderDbContext context,
                [FromQuery] int page = 1,
                [FromQuery] int pageSize = 10) =>
            {
                var query = context.Orders
                    .Where(o => o.Status == status)
                    .Include(o => o.Items)
                    .OrderByDescending(o => o.CreatedAt);

                var totalCount = await query.CountAsync();
                var orders = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return Results.Ok(new
                {
                    Status = status.ToString(),
                    Orders = orders.Select(OrderResponse.FromOrder),
                    Pagination = new
                    {
                        Page = page,
                        PageSize = pageSize,
                        TotalCount = totalCount,
                        TotalPages = (int)Math.Ceiling((double)totalCount / pageSize),
                        HasNext = page * pageSize < totalCount,
                        HasPrevious = page > 1
                    }
                });
            })
            .WithName("GetOrdersByStatus")
            .WithSummary("Get paginated orders filtered by status");

            // 添加验证 seed 数据完整性的 endpoint
            group.MapGet("/validate", async (OrderDbContext context, SeedDataService seedService) =>
            {
                var validationIssues = new List<string>();
                var totalOrders = await context.Orders.CountAsync();
                var totalItems = await context.OrderItems.CountAsync();
                var report = await seedService.GetSeedDataReportAsync();

                // 验证数据一致性
                var orphanedItems = await context.OrderItems
                    .Where(i => !context.Orders.Any(o => o.OrderId == i.OrderId))
                    .CountAsync();

                if (orphanedItems > 0)
                {
                    validationIssues.Add($"Found {orphanedItems} orphaned order items");
                }

                // 验证订单金额计算
                var orderAmountIssues = await context.Orders
                    .Include(o => o.Items)
                    .Where(o => Math.Abs(o.TotalAmount - o.Items.Sum(i => i.Quantity * i.UnitPrice)) > 0.01m)
                    .Select(o => o.OrderId)
                    .ToListAsync();

                if (orderAmountIssues.Any())
                {
                    validationIssues.Add($"Found {orderAmountIssues.Count} orders with incorrect total amounts");
                }

                // 验证创建时间逻辑
                var invalidDates = await context.Orders
                    .Where(o => o.UpdatedAt.HasValue && o.UpdatedAt.Value < o.CreatedAt)
                    .CountAsync();

                if (invalidDates > 0)
                {
                    validationIssues.Add($"Found {invalidDates} orders with invalid date ranges");
                }

                var validation = new
                {
                    IsValid = !validationIssues.Any(),
                    Issues = validationIssues,
                    Summary = new
                    {
                        TotalOrders = totalOrders,
                        TotalItems = totalItems,
                        OrphanedItems = orphanedItems,
                        OrdersWithAmountIssues = orderAmountIssues.Count,
                        OrdersWithDateIssues = invalidDates
                    },
                    LastSeeded = report.SeededAt,
                    DatabaseName = report.DatabaseName
                };

                return Results.Ok(validation);
            })
            .WithName("ValidateSeedData")
            .WithSummary("Validate seed data integrity and consistency");

            // 添加获取可用的产品列表 endpoint
            group.MapGet("/products", async (OrderDbContext context) =>
            {
                var products = await context.OrderItems
                    .GroupBy(i => new { i.ProductName, i.UnitPrice })
                    .Select(g => new
                    {
                        ProductName = g.Key.ProductName,
                        UnitPrice = g.Key.UnitPrice,
                        TotalOrders = g.Select(i => i.OrderId).Distinct().Count(),
                        TotalQuantity = g.Sum(i => i.Quantity),
                        TotalRevenue = g.Sum(i => i.Quantity * i.UnitPrice),
                        FirstOrderedAt = context.OrderItems
                            .Where(i => i.ProductName == g.Key.ProductName)
                            .OrderBy(i => i.OrderId)
                            .Select(i => i.OrderId)
                            .FirstOrDefault()
                    })
                    .OrderByDescending(p => p.TotalRevenue)
                    .ToListAsync();

                return Results.Ok(new
                {
                    TotalProducts = products.Count,
                    Products = products
                });
            })
            .WithName("GetSeedProducts")
            .WithSummary("Get list of products available in seed data");

            return group;
        }
    }
}
