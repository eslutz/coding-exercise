using Dapper;
using StargateAPI.Business.Data;

namespace StargateAPI.Business.Services
{
    // Service interface for logging API process operations.
    // Provides methods to log both successful operations and exceptions to the database.
    public interface IProcessLogService
    {
        Task LogSuccessAsync(string processName, string message, CancellationToken cancellationToken = default);
        Task LogExceptionAsync(string processName, Exception exception, CancellationToken cancellationToken = default);
    }

    // Implementation of process logging service.
    // Logs API operations and errors to the ProcessLog table for monitoring and debugging.
    public class ProcessLogService : IProcessLogService
    {
        private readonly StargateContext _context;

        public ProcessLogService(StargateContext context)
        {
            _context = context;
        }

        // Logs a successful operation to the database.
        // Creates a ProcessLog entry with "Success" level and the provided message.
        public async Task LogSuccessAsync(string processName, string message, CancellationToken cancellationToken = default)
        {
            var log = new ProcessLog
            {
                ProcessName = processName,
                Message = message,
                LogLevel = "Success",
                Timestamp = DateTime.UtcNow
            };

            var query = @"INSERT INTO [ProcessLog] (ProcessName, Message, LogLevel, Timestamp)
                          VALUES (@ProcessName, @Message, @LogLevel, @Timestamp)";
            var command = new CommandDefinition(query, log, cancellationToken: cancellationToken);
            await _context.Connection.ExecuteAsync(command);
        }

        // Logs an exception to the database.
        // Creates a ProcessLog entry with "Error" level, exception message, and full exception details.
        public async Task LogExceptionAsync(string processName, Exception exception, CancellationToken cancellationToken = default)
        {
            var log = new ProcessLog
            {
                ProcessName = processName,
                Message = exception.Message,
                LogLevel = "Error",
                Timestamp = DateTime.UtcNow,
                ExceptionDetails = exception.ToString()  // Includes stack trace for debugging
            };

            var query = @"INSERT INTO [ProcessLog] (ProcessName, Message, LogLevel, Timestamp, ExceptionDetails)
                          VALUES (@ProcessName, @Message, @LogLevel, @Timestamp, @ExceptionDetails)";
            var command = new CommandDefinition(query, log, cancellationToken: cancellationToken);
            await _context.Connection.ExecuteAsync(command);
        }
    }
}
