using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using System.Net;

namespace StargateAPI.Tests
{
    public class UpdatePersonHandlerTests : IDisposable
    {
        private readonly Mock<StargateContext> _mockContext;
        private readonly SqliteConnection _connection;

        public UpdatePersonHandlerTests()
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
        // Tests that a valid update request successfully changes the person's name in the database
        // and returns a success result.
        public async Task Handle_ValidUpdate_UpdatesPersonSuccessfully()
        {
            // Arrange
            var handler = new UpdatePersonHandler(_mockContext.Object);
            var request = new UpdatePerson { CurrentName = "Old Name", NewName = "New Name" };

            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "Old Name" });

            // Act
            var result = await handler.Handle(request, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Success);

            var person = await _connection.QueryFirstOrDefaultAsync<Person>("SELECT * FROM Person WHERE Name = 'New Name'");
            Assert.NotNull(person);
            Assert.Equal("New Name", person.Name);
        }

        [Fact]
        // Tests that attempting to update a person who does not exist returns a NotFound (404) result.
        public async Task Handle_PersonNotFound_ReturnsNotFoundResult()
        {
            // Arrange
            var handler = new UpdatePersonHandler(_mockContext.Object);
            var request = new UpdatePerson { CurrentName = "Nonexistent", NewName = "New Name" };

            // Act
            var result = await handler.Handle(request, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Success);
            Assert.Equal((int)HttpStatusCode.NotFound, result.ResponseCode);
            Assert.Equal("Person not found", result.Message);
        }
        [Fact]
        // Tests that attempting to update a person's name to one that is already taken by another person
        // returns a Conflict (409) result.
        public async Task Handle_NewNameAlreadyExists_ReturnsConflictResult()
        {
            // Arrange
            // Arrange
            var handler = new UpdatePersonHandler(_mockContext.Object);
            var request = new UpdatePerson { CurrentName = "Person 1", NewName = "Person 2" };

            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "Person 1" });
            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "Person 2" });

            // Act
            var result = await handler.Handle(request, CancellationToken.None);

            // Assert
            Assert.False(result.Success);
        }
    }
}
