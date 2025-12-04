using MessageLibraryWolverineDemo.Data;
using MessageLibraryWolverineDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace MessageLibraryWolverineDemo.Services
{
    public class MessageLoggingService
    {
        private readonly OrderDbContext _context;
        private readonly ILogger<MessageLoggingService> _logger;

        public MessageLoggingService(OrderDbContext context, ILogger<MessageLoggingService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task LogMessageStartAsync(string messageType, string messageId, string? orderId = null, string workerId = "worker-1")
        {
            try
            {
                var log = new MessageProcessingLog
                {
                    MessageType = messageType,
                    MessageId = messageId,
                    OrderId = orderId,
                    WorkerId = workerId,
                    StartedAt = DateTime.UtcNow,
                    IsSuccess = false
                };

                _context.MessageProcessingLogs.Add(log);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to log message start: {MessageType} {MessageId}", messageType, messageId);
            }
        }

        public async Task LogMessageCompleteAsync(string messageId, bool isSuccess, string? errorMessage = null)
        {
            try
            {
                var log = await _context.MessageProcessingLogs
                    .FirstOrDefaultAsync(l => l.MessageId == messageId && !l.CompletedAt.HasValue);

                if (log != null)
                {
                    log.CompletedAt = DateTime.UtcNow;
                    log.IsSuccess = isSuccess;
                    log.ErrorMessage = errorMessage;

                    if (log.CompletedAt.HasValue)
                    {
                        log.ProcessingTimeMs = (int)(log.CompletedAt.Value - log.StartedAt).TotalMilliseconds;
                    }

                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to log message completion: {MessageId}", messageId);
            }
        }

        public async Task CleanupOldLogsAsync(int daysToKeep = 7)
        {
            try
            {
                var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);
                var oldLogs = _context.MessageProcessingLogs.Where(l => l.StartedAt < cutoffDate);
                _context.MessageProcessingLogs.RemoveRange(oldLogs);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to cleanup old message logs");
            }
        }
    }
}