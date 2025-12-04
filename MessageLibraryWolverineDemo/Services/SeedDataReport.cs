namespace MessageLibraryWolverineDemo.Services
{
    public class SeedDataReport
    {
        public int TotalOrders { get; set; }
        public int TotalItems { get; set; }
        public Dictionary<string, int> StatusCounts { get; set; } = new();
        public dynamic? RecentOrders { get; set; }
        public string? DatabaseName { get; set; }
        public DateTime SeededAt { get; set; }
        public string? Message { get; set; }
    }
}