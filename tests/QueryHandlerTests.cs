using Dapper;
using Microsoft.EntityFrameworkCore;
using Moq;
using Moq.Dapper;
using StargateAPI.Business.Data;
using StargateAPI.Business.Dtos;
using StargateAPI.Business.Queries;
using System.Data.Common;

namespace StargateAPI.Tests
{
    public class QueryHandlerTests
    {
        private readonly Mock<StargateContext> _mockContext;
        private readonly Mock<DbConnection> _mockConnection;

        public QueryHandlerTests()
        {
            _mockConnection = new Mock<DbConnection>();
            _mockContext = new Mock<StargateContext>(new DbContextOptions<StargateContext>());
            _mockContext.Setup(c => c.Connection).Returns(_mockConnection.Object);
        }

        [Fact]
        // Tests that the GetPeople query returns all people currently in the database.
        public async Task GetPeople_ReturnsAllPeople()
        {
            // Arrange
            var people = new List<PersonAstronaut>
            {
                new PersonAstronaut { PersonId = 1, Name = "John Doe", CurrentRank = "Captain" },
                new PersonAstronaut { PersonId = 2, Name = "Jane Doe", CurrentRank = "" }
            };

            _mockConnection.SetupDapperAsync(c => c.QueryAsync<PersonAstronaut>(
                It.IsAny<CommandDefinition>()))
                .ReturnsAsync(people);

            var handler = new GetPeopleHandler(_mockContext.Object);

            // Act
            var result = await handler.Handle(new GetPeople(), CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.People.Count);
            Assert.Equal("Captain", result.People[0].CurrentRank);
            Assert.Equal("John Doe", result.People[0].Name);
            Assert.Equal("Jane Doe", result.People[1].Name);
        }

        [Fact]
        // Tests that the GetPersonByName query returns the correct person record when a valid name is provided.
        public async Task GetPersonByName_ValidName_ReturnsPerson()
        {
            // Arrange
            var person = new PersonAstronaut { PersonId = 1, Name = "John Doe", CurrentRank = "Captain" };

            _mockConnection.SetupDapperAsync(c => c.QueryAsync<PersonAstronaut>(
                It.IsAny<CommandDefinition>()))
                .ReturnsAsync(new List<PersonAstronaut> { person });

            var handler = new GetPersonByNameHandler(_mockContext.Object);

            // Act
            var result = await handler.Handle(new GetPersonByName { Name = "John Doe" }, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.Person);
            Assert.Equal("John Doe", result.Person.Name);
            Assert.Equal("Captain", result.Person.CurrentRank);
        }

    }
}
