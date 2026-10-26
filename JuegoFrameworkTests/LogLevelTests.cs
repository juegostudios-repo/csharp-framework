using JuegoFramework;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace JuegoFrameworkTests
{
    /// <summary>
    /// LOG_LEVEL against the Microsoft overrides in Application.InitLogger. Each test sets the
    /// variable, rebuilds the global logger and restores both afterwards, so it shares a
    /// collection with every other test class that calls InitLogger.
    /// </summary>
    [Collection(GlobalLoggerCollection.NAME)]
    public class LogLevelTests
    {
        private const string HTTP_LOGGING = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";

        private static bool IsEnabled(string logLevel, string sourceContext, LogEventLevel level)
        {
            var logLevelBefore = Environment.GetEnvironmentVariable("LOG_LEVEL");
            Environment.SetEnvironmentVariable("LOG_LEVEL", logLevel);
            try
            {
                Application.InitLogger();
                return Log.Logger.ForContext(Constants.SourceContextPropertyName, sourceContext).IsEnabled(level);
            }
            finally
            {
                Environment.SetEnvironmentVariable("LOG_LEVEL", logLevelBefore);
                Application.InitLogger();
            }
        }

        [Fact]
        public void Warning_SilencesHttpLogging()
        {
            Assert.False(IsEnabled("Warning", HTTP_LOGGING, LogEventLevel.Information));
            Assert.True(IsEnabled("Warning", HTTP_LOGGING, LogEventLevel.Warning));
        }

        [Fact]
        public void Warning_SilencesMicrosoftInformation()
        {
            Assert.False(IsEnabled("Warning", "Microsoft.Hosting.Lifetime", LogEventLevel.Information));
        }

        [Fact]
        public void Debug_KeepsHttpLoggingAndMicrosoftAtInformation()
        {
            Assert.True(IsEnabled("Debug", HTTP_LOGGING, LogEventLevel.Information));
            Assert.False(IsEnabled("Debug", "Microsoft.Hosting.Lifetime", LogEventLevel.Debug));
            Assert.False(IsEnabled("Debug", "Microsoft.AspNetCore.Routing", LogEventLevel.Information));
        }
    }

    /// <summary>
    /// Test classes that replace the global Serilog logger, kept from running at the same time.
    /// </summary>
    [CollectionDefinition(NAME)]
    public class GlobalLoggerCollection
    {
        public const string NAME = "GlobalLogger";
    }
}
