namespace MessageLibraryWolverineDemo.Services
{
    public interface IClock
    {
        DateTime UtcNow { get; }
        DateTime Now { get; }
        DateOnly Today { get; }

        Task Delay(TimeSpan delay, CancellationToken cancellationToken = default);
        Task Delay(int millisecondsDelay, CancellationToken cancellationToken = default);
    }
}
