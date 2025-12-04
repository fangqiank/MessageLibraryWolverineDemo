namespace MessageLibraryWolverineDemo.Models
{
    public class SeedDataRequest
    {
        public bool ForceReset { get; set; } = false;
        public bool SeedAll { get; set; } = true;
        public bool IncludeTestCustomers { get; set; } = true;
        public bool IncludeTestProducts { get; set; } = true;
        public int OrderCount { get; set; } = 20;
        public string? Notes { get; set; }
    }

    public class UpdateOrderStatusRequest
    {
        public OrderStatus Status { get; set; }
    }
}
