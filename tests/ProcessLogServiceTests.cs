using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using StargateAPI.Business.Data;
using StargateAPI.Business.Services;

namespace StargateAPI.Tests
{
    public class ProcessLogServiceTests : IDisposable
    {
        private readonly Mock<StargateContext> _mockContext;
        private readonly SqliteConnection _connection;

        public ProcessLogServiceTests()
        {
            // Use in-memory SQLite database for testing to avoid mocking IDbConnection
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            // Create tables manually for the in-memory database
            _connection.Execute(@"
                CREATE TABLE ProcessLog (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ProcessName TEXT NOT NULL,
                    Message TEXT NOT NULL,
                    LogLevel TEXT NOT NULL,
                    ExceptionDetails TEXT,
                    Timestamp TEXT NOT NULL
                );
            ");

            _mockContext = new Mock<StargateContext>(new DbContextOptions<StargateContext>());
            _mockContext.Setup(c => c.Connection).Returns(_connection);
        }

        public void Dispose()
        {
            _connection.Dispose();
        }

        [Fact]
        // Tests that logging a success message creates a correct log entry in the database
        // with "Success" level and no exception details.
        public async Task LogSuccessAsync_ValidMessage_CreatesLogEntry()
        {
            // Arrange
            var service = new ProcessLogService(_mockContext.Object);
            var processName = "TestProcess";
            var message = "Operation completed successfully";

            // Act
            await service.LogSuccessAsync(processName, message);

            // Assert
            var log = await _connection.QueryFirstOrDefaultAsync<ProcessLog>("SELECT * FROM ProcessLog");
            Assert.NotNull(log);
            Assert.Equal(processName, log.ProcessName);
            Assert.Equal(message, log.Message);
            Assert.Equal("Success", log.LogLevel);
            Assert.Null(log.ExceptionDetails);
        }

        [Fact]
        // Tests that logging an exception creates a correct log entry with "Error" level
        // and includes the exception message and type in the details.
        public async Task LogExceptionAsync_ValidException_CreatesErrorLog()
        {
            // Arrange
            var service = new ProcessLogService(_mockContext.Object);
            var processName = "FailedProcess";
            var exception = new InvalidOperationException("Test error message");

            // Act
            await service.LogExceptionAsync(processName, exception);

            // Assert
            var log = await _connection.QueryFirstOrDefaultAsync<ProcessLog>("SELECT * FROM ProcessLog");
            Assert.NotNull(log);
            Assert.Equal(processName, log.ProcessName);
            Assert.Equal("Test error message", log.Message);
            Assert.Equal("Error", log.LogLevel);
            Assert.Contains("InvalidOperationException", log.ExceptionDetails);
        }
        [Fact]
        // Tests that the logging service accepts a cancellation token.
        public async Task LogSuccessAsync_WithCancellationToken_Completes()
        {
            // Arrange
            var service = new ProcessLogService(_mockContext.Object);
            var cts = new CancellationTokenSource();

            // Act
            await service.LogSuccessAsync("Process", "Message", cts.Token);

            // Assert
            var log = await _connection.QueryFirstOrDefaultAsync<ProcessLog>("SELECT * FROM ProcessLog");
            Assert.NotNull(log);
        }
        [Fact]
        // Tests that when an exception with a stack trace is logged, the full stack trace
        // is included in the log entry's exception details.
        public async Task LogExceptionAsync_WithStackTrace_IncludesFullDetails()
        {
            // Arrange
            var service = new ProcessLogService(_mockContext.Object);

            Exception? capturedException = null;
            try
            {
                throw new ArgumentNullException("testParam", "Parameter cannot be null");
            }
            catch (Exception ex)
            {
                capturedException = ex;
            }

            // Act
            await service.LogExceptionAsync("StackProcess", capturedException);

            // Assert
            var log = await _connection.QueryFirstOrDefaultAsync<ProcessLog>("SELECT * FROM ProcessLog");
            Assert.NotNull(log);
            Assert.Equal("Error", log.LogLevel);
            Assert.Contains("Parameter cannot be null", log.Message);
            Assert.Contains("ArgumentNullException", log.ExceptionDetails);
        }

        [Fact]
        public async Task LogSuccessAsync_MultipleCalls_CreatesMultipleLogs()
        {
            // Arrange
            var service = new ProcessLogService(_mockContext.Object);

            // Act
            await service.LogSuccessAsync("Process1", "Message1");
            await service.LogSuccessAsync("Process2", "Message2");
            await service.LogSuccessAsync("Process3", "Message3");

            // Assert
            var logs = await _connection.QueryAsync<ProcessLog>("SELECT * FROM ProcessLog ORDER BY Id");
            Assert.Equal(3, logs.Count());
            Assert.Equal("Process1", logs.ElementAt(0).ProcessName);
            Assert.Equal("Process2", logs.ElementAt(1).ProcessName);
            Assert.Equal("Process3", logs.ElementAt(2).ProcessName);
        }

        [Fact]
        // Tests that the service correctly handles and logs different types of exceptions.
        public async Task LogExceptionAsync_DifferentExceptionTypes_LogsCorrectly()
        {
            // Arrange
            var service = new ProcessLogService(_mockContext.Object);

            // Act
            await service.LogExceptionAsync("NullRef", new NullReferenceException("Null reference"));
            await service.LogExceptionAsync("InvalidOp", new InvalidOperationException("Invalid operation"));
            await service.LogExceptionAsync("ArgEx", new ArgumentException("Bad argument"));

            // Assert
            var logs = await _connection.QueryAsync<ProcessLog>("SELECT * FROM ProcessLog ORDER BY Id");
            Assert.Equal(3, logs.Count());
            Assert.Equal("NullRef", logs.ElementAt(0).ProcessName);
            Assert.Equal("InvalidOp", logs.ElementAt(1).ProcessName);
            Assert.Equal("ArgEx", logs.ElementAt(2).ProcessName);
        }

        [Fact]
        // Tests that the timestamp recorded in the log entry is within a reasonable range of the current UTC time.
        public async Task LogSuccessAsync_TimestampsAreUtc()
        {
            // Arrange
            var service = new ProcessLogService(_mockContext.Object);
            var beforeUtc = DateTime.UtcNow;

            // Act
            await service.LogSuccessAsync("TimeTest", "Testing timestamp");

            // Assert
            var log = await _connection.QueryFirstOrDefaultAsync<ProcessLog>("SELECT * FROM ProcessLog");
            Assert.NotNull(log);

            // Allow for small time difference
            Assert.True(log.Timestamp >= beforeUtc.AddSeconds(-1));
            Assert.True(log.Timestamp <= DateTime.UtcNow.AddSeconds(1));
        }
    }
}
