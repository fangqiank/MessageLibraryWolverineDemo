using MessageLibraryWolverineDemo.Data;
using MessageLibraryWolverineDemo.Models;
using MessageLibraryWolverineDemo.Services;
using Wolverine;

namespace MessageLibraryWolverineDemo.Extensions
{
    public static class MessageLoggingMiddleware
    {
        public static WolverineOptions UseMessageLogging(this WolverineOptions options)
        {
            // Configure Wolverine message logging
            // This is a placeholder for future Wolverine middleware configuration
            return options;
        }
    }
}