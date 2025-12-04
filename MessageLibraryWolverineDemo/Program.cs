using MessageLibraryWolverineDemo.Data;
using MessageLibraryWolverineDemo.Extensions;
using MessageLibraryWolverineDemo.Models;
using MessageLibraryWolverineDemo.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Wolverine;
using Wolverine.Postgresql;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Add CORS policy for frontend access
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5029", "http://127.0.0.1:5029")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<SeedDataService>();
builder.Services.AddScoped<MessageLoggingService>();

builder.Services.AddDbContext<OrderDbContext>(opts =>
{
    var postgresHost = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost";
    var postgresPort = Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? "5432";
    var postgresDatabase = Environment.GetEnvironmentVariable("POSTGRES_DB") ?? "wolverine_orders";
    var postgresUser = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "postgres";
    var postgresPassword = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "postgres";

    var connectionString = $"Host={postgresHost};Port={postgresPort};Database={postgresDatabase};Username={postgresUser};Password={postgresPassword};Timeout=30;CommandTimeout=30;KeepAlive=30;Maximum Pool Size=100;Minimum Pool Size=5;";
    opts.UseNpgsql(connectionString);
    opts.EnableSensitiveDataLogging(builder.Environment.IsDevelopment());

    Console.WriteLine($"OrderDbContext will use PostgreSQL:");
    Console.WriteLine($"  Host: {postgresHost}:{postgresPort}");
    Console.WriteLine($"  Database: {postgresDatabase}");
});

builder.Host.UseWolverine(opts =>
{
    opts.Discovery.IncludeAssembly(typeof(Program).Assembly);

    opts.UseEntityFrameworkCoreTransactions();

    var postgresHost = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost";
    var postgresPort = Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? "5432";
    var postgresDatabase = Environment.GetEnvironmentVariable("POSTGRES_DB") ?? "wolverine_orders";
    var postgresUser = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "postgres";
    var postgresPassword = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "postgres";

    var connectionString = $"Host={postgresHost};Port={postgresPort};Database={postgresDatabase};Username={postgresUser};Password={postgresPassword};Timeout=30;CommandTimeout=30;KeepAlive=30;Maximum Pool Size=100;Minimum Pool Size=5;";

    Console.WriteLine($"Wolverine will use PostgreSQL for persistence:");
    Console.WriteLine($"  Host: {postgresHost}:{postgresPort}");
    Console.WriteLine($"  Database: {postgresDatabase}");
    Console.WriteLine($"  User: {postgresUser}");

    // Configure Persistence and Transport
    opts.PersistMessagesWithPostgresql(connectionString, "wolverine")
        .EnableMessageTransport();

    // 配置PostgreSQL持久化
    opts.PublishAllMessages()
        .ToPostgresqlQueue("orders");
    

    // 配置SQLite持久化（原有方式）
    //opts.PublishAllMessages()
    //    .ToLocalQueue("orders")
    //    .UseDurableInbox();

    opts.Policies.UseDurableLocalQueues();

    opts.Policies.OnException<Exception>()
        .RetryWithCooldown(
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(250),
            TimeSpan.FromMilliseconds(500)
        );
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    var seedService = scope.ServiceProvider.GetRequiredService<SeedDataService>();

    Console.WriteLine("Initializing PostgreSQL database...");

    db.Database.EnsureCreated();

    // Only seed if database is empty to preserve data between restarts
    var hasExistingData = await db.Orders.AnyAsync();
    await seedService.SeedAsync(forceReset: false, notes: hasExistingData ? "Database contains data, preserving existing records" : "Empty database, performing initial seeding");

    Console.WriteLine("Database initialization completed.");
}

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    app.MapGet("/debug/db-path", () =>
    {
        var folder = Environment.SpecialFolder.LocalApplicationData;
        var path = Environment.GetFolderPath(folder);
        var dbPath = Path.Join(path, "orders.db");
        return Results.Ok(new
        {
            DatabasePath = dbPath,
            Exists = File.Exists(dbPath)
        });
    }).WithTags("Debug").ExcludeFromDescription();

}

app.UseCors("AllowFrontend");
app.UseHttpsRedirection();

app.UseStaticFiles();

app.MapGroup("/api/seed")
   .WithTags("Seed Data")
   .MapSeedDataEndpoints();

app.MapGet("/", () => Results.File("index.html", "text/html"))
    .WithTags("Health");

app.MapGet("/api/orders", async (
    OrderDbContext context,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    [FromQuery] OrderStatus? status = null
    ) =>
{
    var query = context.Orders.AsQueryable();

    if (status.HasValue)
    {
        query = query.Where(o => o.Status == status.Value);
    }

    var totalCount = await query.CountAsync();
    var orders = await query
        .Include(o => o.Items)
        .OrderByDescending(o => o.CreatedAt)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    var response = new OrdersListResponse
    {
        Orders = orders.Select(OrderResponse.FromOrder).ToList(),
        TotalCount = totalCount,
        Page = page,
        PageSize = pageSize
    };

    return Results.Ok(response);
}).WithTags("Orders");

app.MapGet("/api/orders/{id}", async (Guid id, OrderDbContext context) =>
{
    var order = await context.Orders
        .Include(o => o.Items)
        .FirstOrDefaultAsync(o => o.OrderId == id);

    if (order is null)
        return Results.NotFound(new { Message = $"Order {id} not found" });

    return Results.Ok(OrderResponse.FromOrder(order));
}).WithTags("Orders");

app.MapPost("/api/orders", async (CreateOrderRequest request, IMessageBus bus) =>
{

    if (request.Items == null || !request.Items.Any())
        return Results.BadRequest(new { Error = "Order must contain at least one item" });

    var validationErrors = request.Items
        .SelectMany(item => item.Validate())
        .ToList();

    if (validationErrors.Any())
        return Results.BadRequest(new { Errors = validationErrors });

    var totalAmount = request.Items.Sum(i => i.Quantity * i.UnitPrice);

    var command = new CreateOrderCommand
    {
        OrderId = Guid.NewGuid(),
        CustomerId = request.CustomerId,
        Items = request.Items,
        TotalAmount = totalAmount,
        CustomerNote = request.CustomerNote,
        RequestedAt = DateTime.UtcNow
    };

    await bus.InvokeAsync(command);

    return Results.Accepted($"/api/orders/{command.OrderId}", new
    {
        OrderId = command.OrderId,
        Status = "Pending",
        Message = "Order creation initiated",
        EstimatedCompletion = DateTime.UtcNow.AddSeconds(10),
        Summary = new
        {
            ItemCount = request.Items.Count,
            TotalAmount = totalAmount,
            Items = request.Items.Select(i => new
            {
                i.ProductName,
                i.Quantity,
                i.UnitPrice,
                LineTotal = i.Quantity * i.UnitPrice
            })
        }
    });
}).WithTags("Orders").Produces(202);

app.MapPost("/api/orders/{id}/process", async (
    Guid id,
    [FromBody] ProcessOrderRequest? request,
    IMessageBus bus
    ) =>
{
    var command = new ProcessOrderCommand
    {
        OrderId = id,
        ProcessedBy = request?.ProcessedBy ?? "API User",
        RequestedAt = DateTime.UtcNow
    };

    await bus.InvokeAsync(command);

    return Results.Accepted(
        $"/api/orders/{id}/status",  
        new 
        {
            OrderId = id,
            Status = "Processing",
            Message = "Order processing initiated",
            ProcessedBy = command.ProcessedBy,
            CheckStatusUri = $"/api/orders/{id}/status"
        });
}).WithTags("Orders");

app.MapPost("/api/orders/{id}/cancel", async (
    Guid id,
    [FromBody] CancelOrderRequest request,
    IMessageBus bus) =>
{
    if (string.IsNullOrWhiteSpace(request.Reason))
        return Results.BadRequest(new { Error = "Cancellation reason is required" });

    var command = new CancelOrderCommand
    {
        OrderId = id,
        Reason = request.Reason,
        CancelledBy = request.CancelledBy ?? "API User",
        RequestedAt = DateTime.UtcNow
    };

    await bus.InvokeAsync(command);

    return Results.Accepted(
        $"/api/orders/{id}/status",
        new
        {
            OrderId = id,
            Status = "Cancelling",
            Message = "Order cancellation initiated",
            Reason = command.Reason
        });
}).WithTags("Orders");

app.MapPost("/api/orders/batch", async (List<CreateOrderRequest> requests, IMessageBus bus) =>
{
    if (requests == null || !requests.Any())
        return Results.BadRequest(new { Error = "No orders provided" });

    var batchId = Guid.NewGuid();
    var commands = new List<CreateOrderCommand>();

    foreach (var request in requests)
    {
        var command = new CreateOrderCommand
        {
            OrderId = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            Items = request.Items,
            TotalAmount = request.Items.Sum(i => i.Quantity * i.UnitPrice),
            CustomerNote = request.CustomerNote,
            RequestedAt = DateTime.UtcNow
        };
        commands.Add(command);

        await bus.InvokeAsync(command);
    }

    return Results.Accepted(
        $"/api/batch/{batchId}/status",
        new
        {
            BatchId = batchId,
            Message = "Batch processing initiated",
            TotalOrders = commands.Count,
            OrderIds = commands.Select(c => c.OrderId),
            EstimatedCompletion = DateTime.UtcNow.AddSeconds(commands.Count * 2)
        });
}).WithTags("Orders");

app.MapGet("/api/orders/stats", async (OrderDbContext context) =>
{
    var totalOrders = await context.Orders.CountAsync();
    var totalRevenue = await context.Orders.SumAsync(o => o.TotalAmount);
    var pendingOrders = await context.Orders.CountAsync(o => o.Status == OrderStatus.Pending);
    var completedOrders = await context.Orders.CountAsync(o => o.Status == OrderStatus.Completed);

    var topProducts = await context.OrderItems
        .GroupBy(i => i.ProductName)
        .Select(g => new { Product = g.Key, Count = g.Sum(i => i.Quantity) })
        .OrderByDescending(x => x.Count)
        .Take(10)
        .ToDictionaryAsync(x => x.Product, x => x.Count);

    var stats = new OrderStatsResponse
    {
        TotalOrders = totalOrders,
        TotalRevenue = totalRevenue,
        PendingOrders = pendingOrders,
        CompletedOrders = completedOrders,
        ItemsByProduct = topProducts
    };

    return Results.Ok(stats);
}).WithTags("Orders");

app.MapGet("/api/orders/{id}/status-info", async (Guid id, OrderDbContext context) =>
{
    var order = await context.Orders.FindAsync(id);

    if (order == null)
        return Results.NotFound(new { Message = $"Order {id} not found" });

    object GetNextSteps(OrderStatus status, Guid orderId) => status switch
    {
        OrderStatus.Pending => new
        {
            Action = "process",
            Method = "POST",
            Url = $"/api/orders/{orderId}/process"
        },
        OrderStatus.Processing => new
        {
            Action = "wait",
            Message = "Order is being processed",
            CheckAgainIn = "5 seconds",
            StatusUrl = $"/api/orders/{orderId}/status-info"
        },
        OrderStatus.Completed => new
        {
            Action = "view",
            Method = "GET",
            Url = $"/api/orders/{orderId}",
            CanDownloadInvoice = true,
            InvoiceUrl = $"/api/orders/{orderId}/invoice"
        },
        OrderStatus.Cancelled => new
        {
            Action = "none",
            Message = "Order was cancelled",
            CanReorder = true,
            ReorderUrl = "/api/orders"
        },
        _ => new { Action = "unknown", Message = "Unknown status" }
    };

    return Results.Ok(new
    {
        OrderId = id,
        Status = order.Status.ToString(),
        CurrentStatus = order.Status,
        CreatedAt = order.CreatedAt,
        LastUpdated = order.UpdatedAt,
        TotalAmount = order.TotalAmount,
        ItemCount = await context.OrderItems.CountAsync(i => i.OrderId == id),
        CanCancel = order.Status == OrderStatus.Pending || order.Status == OrderStatus.Processing,
        NextSteps = GetNextSteps(order.Status, id), // ✅ 传递 id 作为参数
        Links = new
        {
            Self = $"/api/orders/{id}/status-info",
            Order = $"/api/orders/{id}",
            Cancel = order.Status == OrderStatus.Pending || order.Status == OrderStatus.Processing
                ? $"/api/orders/{id}/cancel"
                : null,
            Process = order.Status == OrderStatus.Pending
                ? $"/api/orders/{id}/process"
                : null
        }
    });
}).WithTags("Orders");

// Add Wolverine status monitoring endpoints
app.MapGet("/api/wolverine/status", (IHostEnvironment env, IServiceProvider sp) =>
{
    try
    {
        // Try to get Wolverine runtime for detailed status
        var runtime = sp.GetService<Wolverine.Runtime.WolverineRuntime>();

        return Results.Ok(new
        {
            IsRunning = true,
            Environment = env.EnvironmentName,
            Timestamp = DateTime.UtcNow,
            NodeId = runtime?.Options.ServiceName ?? "Unknown",
            TransportStatus = "PostgreSQL Transport Active",
            MessageHandlers = "Initialized",
            Persistence = "PostgreSQL",
            Status = "Healthy"
        });
    }
    catch (Exception ex)
    {
        return Results.Ok(new
        {
            IsRunning = true,
            Environment = env.EnvironmentName,
            Timestamp = DateTime.UtcNow,
            Status = "Basic Check",
            Note = "Detailed runtime info unavailable",
            Error = ex.Message
        });
    }
}).WithTags("Wolverine");

app.MapGet("/api/wolverine/queue/stats", async (OrderDbContext context) =>
{
    try
    {
        var now = DateTime.UtcNow;
        var oneHourAgo = now.AddHours(-1);
        var oneDayAgo = now.AddDays(-1);

        // Get order statistics from database
        var totalOrders = await context.Orders.CountAsync();
        var pendingOrders = await context.Orders.CountAsync(o => o.Status == OrderStatus.Pending);
        var processingOrders = await context.Orders.CountAsync(o => o.Status == OrderStatus.Processing);
        var completedOrders = await context.Orders.CountAsync(o => o.Status == OrderStatus.Completed);
        var cancelledOrders = await context.Orders.CountAsync(o => o.Status == OrderStatus.Cancelled);

        // Get message processing statistics from database
        var totalMessages = await context.MessageProcessingLogs.CountAsync();
        var successfulMessages = await context.MessageProcessingLogs.CountAsync(l => l.IsSuccess);
        var failedMessages = await context.MessageProcessingLogs.CountAsync(l => !l.IsSuccess);

        // Get messages from last hour for processing rate calculation
        var recentMessages = await context.MessageProcessingLogs
            .Where(l => l.StartedAt >= oneHourAgo)
            .ToListAsync();

        var processingRate = recentMessages.Count > 0 ? recentMessages.Count : 0;

        // Calculate error rate from last 24 hours
        var last24HourMessages = await context.MessageProcessingLogs
            .Where(l => l.StartedAt >= oneDayAgo)
            .ToListAsync();

        var errorRate = last24HourMessages.Count > 0
            ? (decimal)last24HourMessages.Count(m => !m.IsSuccess) / last24HourMessages.Count * 100
            : 0m;

        // Calculate average response time from successful completions
        var avgResponseTime = await context.MessageProcessingLogs
            .Where(l => l.IsSuccess && l.ProcessingTimeMs > 0)
            .DefaultIfEmpty()
            .AverageAsync(l => l != null ? l.ProcessingTimeMs : 0);

        // Get active workers count (distinct workers from last hour)
        var activeWorkers = await context.MessageProcessingLogs
            .Where(l => l.StartedAt >= oneHourAgo)
            .Select(l => l.WorkerId)
            .Distinct()
            .CountAsync();

        // Calculate current queue length (pending + processing orders)
        var currentQueueLength = pendingOrders + processingOrders;

        return Results.Ok(new
        {
            CurrentQueueLength = currentQueueLength,
            ProcessingRate = processingRate.ToString(),
            ErrorRate = errorRate.ToString("F2"),
            AvgResponseTime = avgResponseTime.ToString(),
            ActiveWorkers = Math.Max(1, activeWorkers).ToString(),
            FailedMessages = failedMessages.ToString(),
            SuccessfulMessages = successfulMessages.ToString(),
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            ProcessingOrders = processingOrders,
            CompletedOrders = completedOrders,
            CancelledOrders = cancelledOrders,
            TotalMessages = totalMessages,
            Timestamp = now
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Unable to get queue stats: {ex.Message}");
    }
}).WithTags("Wolverine");

app.MapGet("/api/wolverine/endpoints", () =>
{
    return Results.Ok(new
    {
        Endpoints = new[]
        {
            new { Name = "Order Management", Url = "/api/orders", Method = "GET/POST" },
            new { Name = "Seed Data", Url = "/api/seed", Method = "POST/GET/DELETE" },
            new { Name = "Wolverine Status", Url = "/api/wolverine/status", Method = "GET" },
            new { Name = "Queue Stats", Url = "/api/wolverine/queue/stats", Method = "GET" },
            new { Name = "Order Statistics", Url = "/api/orders/stats", Method = "GET" }
        },
        HealthStatus = "All endpoints operational",
        Timestamp = DateTime.UtcNow
    });
}).WithTags("Wolverine");

app.MapPut("/api/orders/{id}/status", async (
    Guid id,
    [FromBody] UpdateOrderStatusRequest request,
    OrderDbContext context,
    ILogger<Program> logger
) =>
{
    logger.LogInformation("Attempting to update order {OrderId} status to {Status}", id, request.Status);

    var order = await context.Orders.FindAsync(id);
    if (order == null)
    {
        logger.LogWarning("Order {OrderId} not found", id);
        return Results.NotFound(new { Message = $"Order {id} not found" });
    }

    var oldStatus = order.Status;
    logger.LogInformation("Order {OrderId} current status: {OldStatus}, updating to: {NewStatus}", id, oldStatus, request.Status);

    order.Status = request.Status;
    order.UpdatedAt = DateTime.UtcNow;

    try
    {
        var saveResult = await context.SaveChangesAsync();
        logger.LogInformation("SaveChanges completed for order {OrderId}. Rows affected: {RowsAffected}", id, saveResult);

        // Verify the update
        var verifyOrder = await context.Orders.FindAsync(id);
        logger.LogInformation("Order {OrderId} status after update: {VerifyStatus}", id, verifyOrder?.Status);

        return Results.Ok(new
        {
            OrderId = order.OrderId,
            OldStatus = oldStatus.ToString(),
            NewStatus = order.Status.ToString(),
            UpdatedAt = order.UpdatedAt,
            Message = $"Order status updated from {oldStatus} to {order.Status}",
            RowsAffected = saveResult
        });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to update order {OrderId} status", id);
        return Results.Problem($"Failed to update order status: {ex.Message}");
    }
}).WithTags("Orders");

app.Run();
