using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Serilog;
using Serilog.Events;

namespace kTracker.Employee.Services
{
    /// <summary>
    /// Предоставляет статические методы для логирования.
    /// </summary>
    public static class LoggerManager
    {
        private static bool isInitialized = false;
        public static bool IsInitialized { get => isInitialized; set => isInitialized = value; }

        public static void Init()
        {
            var loggerConfiguration = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .Enrich.FromLogContext();

            loggerConfiguration
                .WriteTo.Async(a => a.File(
                    path: @"Logs/log-.txt",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
                ))
                .WriteTo.Console()
                .WriteTo.Debug()
                .WriteTo.Async(a => a.Console());

            Log.Logger = loggerConfiguration.CreateLogger();
            IsInitialized = true;
        }

        public static void Information(string className, string methodName, string message)
        {
            Log.Information("| {0,-25} | {1,-40} | {2}", className, methodName, message);
        }

        public static void Warning(string className, string methodName, string message)
        {
            Log.Warning("| {0,-25} | {1,-40} | {2}", className, methodName, message);
        }

        public static void Error(string className, string methodName, string message)
        {
            Log.Error("| {0,-25} | {1,-40} | {2}", className, methodName, message);
        }

        public static void Information(string className, string message)
        {
            Log.Information("| {0,-25} | {1,-40} |", className, message);
        }

        public static void Warning(string className, string message)
        {
            Log.Warning("| {0,-25} | {1,-40} |", className, message);
        }

        public static void Error(string className, string message)
        {
            Log.Error("| {0,-25} | {1,-40} |", className, message);
        }

        public static void ExtendedError(string className, string methodName, string message, string errorMessage)
        {
            Log.Error("| {0,-25} | {1,-40} | {2}", className, methodName, message);
            Log.Error("| {0,-25} | {1,-40} | {2}", className, methodName, errorMessage);
        }

        public static void CloseAndFlush()
        {
            Log.CloseAndFlush();
        }
    }
}
