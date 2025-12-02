using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;

namespace StargateAPI.Tests
{
    public class CreatePersonHandlerTests : IDisposable
    {
        private readonly Mock<StargateContext> _mockContext;
        private readonly SqliteConnection _connection;

        public CreatePersonHandlerTests()
        {
            // Use in-memory SQLite database for testing to avoid mocking IDbConnection
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            // Create tables manually for the in-memory database
            _connection.Execute(@"
                CREATE TABLE Person (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL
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
        // Tests that a valid person creation request successfully creates a new person record in the database
        // and returns a success result with the new person's ID.
        public async Task Handle_ValidPerson_CreatesPersonSuccessfully()
        {
            // Arrange
            var handler = new CreatePersonHandler(_mockContext.Object);
            var request = new CreatePerson { Name = "John Doe" };

            // Act
            var result = await handler.Handle(request, CancellationToken.None);

            // Assert
            Assert.True(result.Success);
            Assert.NotEqual(0, result.Id);

            var person = await _connection.QueryFirstOrDefaultAsync<Person>("SELECT * FROM Person WHERE Name = 'John Doe'");
            Assert.NotNull(person);
        }

        [Fact]
        // Tests that multiple sequential requests create distinct person records with unique IDs,
        // verifying that the system can handle multiple creations without conflict.
        public async Task Handle_MultiplePeople_CreatesAllSuccessfully()
        {
            // Arrange
            var handler = new CreatePersonHandler(_mockContext.Object);
            var request1 = new CreatePerson { Name = "John Doe" };
            var request2 = new CreatePerson { Name = "Jane Doe" };

            // Act
            var result1 = await handler.Handle(request1, CancellationToken.None);
            var result2 = await handler.Handle(request2, CancellationToken.None);

            // Assert
            Assert.True(result1.Success);
            Assert.True(result2.Success);
            Assert.NotEqual(result1.Id, result2.Id);

            var count = await _connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Person");
            Assert.Equal(2, count);
        }
    }

    public class CreatePersonPreProcessorTests : IDisposable
    {
        private readonly Mock<StargateContext> _mockContext;
        private readonly SqliteConnection _connection;

        public CreatePersonPreProcessorTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            _connection.Execute(@"
                CREATE TABLE Person (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL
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
        // Tests that the pre-processor allows a request for a new person name that does not currently exist in the database.
        public async Task Process_NewPerson_DoesNotThrowException()
        {
            // Arrange
            var preprocessor = new CreatePersonPreProcessor(_mockContext.Object);
            var request = new CreatePerson { Name = "New Person" };

            // Act & Assert
            await preprocessor.Process(request, CancellationToken.None);
        }

        [Fact]
        public async Task Process_DuplicatePerson_ThrowsBadHttpRequestException()
        {
            // Arrange
            var preprocessor = new CreatePersonPreProcessor(_mockContext.Object);
            var request = new CreatePerson { Name = "Existing Person" };

            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "Existing Person" });

            // Act & Assert
            await Assert.ThrowsAsync<BadHttpRequestException>(() => preprocessor.Process(request, CancellationToken.None));
        }
    }
}
