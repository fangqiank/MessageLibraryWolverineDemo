
namespace MessageLibraryWolverineDemo.Services
{
    public class FixedClcok : IClock
    {
        private readonly DateTime _fixedTime;

        public FixedClcok(DateTime fixedTime)
        {
            _fixedTime = fixedTime.Kind == DateTimeKind.Utc
            ? fixedTime
            : fixedTime.ToUniversalTime();
        }
        public DateTime UtcNow => _fixedTime;

        public DateTime Now => _fixedTime.ToLocalTime();

        public DateOnly Today => DateOnly.FromDateTime(_fixedTime);

        public Task Delay(TimeSpan delay, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task Delay(int millisecondsDelay, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
