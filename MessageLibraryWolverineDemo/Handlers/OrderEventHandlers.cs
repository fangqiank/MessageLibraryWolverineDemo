using MessageLibraryWolverineDemo.Models;
using Wolverine;

namespace MessageLibraryWolverineDemo.Handlers
{
    public static class OrderEventHandlers
    {
        // 处理 OrderCreatedEvent
        public static async Task Handle(
            OrderCreatedEvent @event,
            ILogger<OrderCreatedEvent> logger,
            IMessageBus bus)
        {
            logger.LogInformation(
                "Order {OrderId} created for customer {CustomerId}. Total: ${TotalAmount}",
                @event.OrderId, @event.CustomerId, @event.TotalAmount);

            // 可以在这里触发其他操作：
            // 1. 发送欢迎邮件
            // 2. 更新客户统计
            // 3. 触发库存检查
            // 4. 发送通知

            // 示例：自动开始处理订单（实际中可能需要人工审核）
            if (@event.TotalAmount < 1000)  // 小金额订单自动处理
            {
                await bus.InvokeAsync(new ProcessOrderCommand
                {
                    OrderId = @event.OrderId,
                    ProcessedBy = "AutoProcessor"
                });
            }
        }

        // 处理 OrderProcessedEvent
        public static async Task Handle(
            OrderProcessedEvent @event,
            ILogger<OrderProcessedEvent> logger,
            IMessageBus bus)
        {
            logger.LogInformation(
                "Order {OrderId} processed by {ProcessedBy} in {Duration:F2} seconds",
                @event.OrderId, @event.ProcessedBy, @event.ProcessingDuration.TotalSeconds);

            // 可以在这里触发：
            // 1. 发送发货通知
            // 2. 更新库存
            // 3. 触发计费流程
            // 4. 发送集成事件到其他服务
        }

        // 处理 OrderCancelledEvent
        public static async Task Handle(
            OrderCancelledEvent @event,
            ILogger<OrderCancelledEvent> logger)
        {
            logger.LogWarning(
                "Order {OrderId} cancelled by {CancelledBy}. Reason: {Reason}. Refund: ${RefundAmount}",
                @event.OrderId, @event.CancelledBy, @event.Reason, @event.RefundAmount);

            // 可以在这里触发：
            // 1. 发送取消确认邮件
            // 2. 触发退款流程
            // 3. 更新库存
            // 4. 通知客服团队
        }
    }
}
