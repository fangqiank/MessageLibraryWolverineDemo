namespace MessageLibraryWolverineDemo.Models
{
    public class MessageProcessingLog
    {
        public Guid Id { get; set; }
        public string MessageType { get; set; } = string.Empty;
        public string MessageId { get; set; } = string.Empty;
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public int ProcessingTimeMs { get; set; }
        public string? OrderId { get; set; }
        public string WorkerId { get; set; } = "worker-1";
    }
}