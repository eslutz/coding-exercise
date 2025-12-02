using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using System.Net;

namespace StargateAPI.Tests
{
    public class CreateAstronautDutyHandlerTests : IDisposable
    {
        private readonly Mock<StargateContext> _mockContext;
        private readonly SqliteConnection _connection;

        public CreateAstronautDutyHandlerTests()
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
                CREATE TABLE AstronautDetail (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    PersonId INTEGER NOT NULL,
                    CurrentRank TEXT NOT NULL,
                    CurrentDutyTitle TEXT NOT NULL,
                    CareerStartDate TEXT NOT NULL,
                    CareerEndDate TEXT
                );
                CREATE TABLE AstronautDuty (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    PersonId INTEGER NOT NULL,
                    Rank TEXT NOT NULL,
                    DutyTitle TEXT NOT NULL,
                    DutyStartDate TEXT NOT NULL,
                    DutyEndDate TEXT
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
        // Tests that assigning a duty to a person for the first time creates both an AstronautDuty record
        // and an AstronautDetail record with the correct initial values.
        public async Task Handle_NewAstronautDuty_CreatesDutyAndDetail()
        {
            // Arrange
            var handler = new CreateAstronautDutyHandler(_mockContext.Object);
            var request = new CreateAstronautDuty
            {
                Name = "John Astronaut",
                Rank = "Captain",
                DutyTitle = "Mission Specialist",
                DutyStartDate = new DateTime(2024, 1, 1)
            };

            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "John Astronaut" });

            // Act
            var result = await handler.Handle(request, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Success);
            Assert.NotEqual(0, result.Id);

            var detail = await _connection.QueryFirstOrDefaultAsync<AstronautDetail>("SELECT * FROM AstronautDetail");
            Assert.NotNull(detail);
            Assert.Equal("Captain", detail.CurrentRank);

            var duty = await _connection.QueryFirstOrDefaultAsync<AstronautDuty>("SELECT * FROM AstronautDuty");
            Assert.NotNull(duty);
            Assert.Equal("Mission Specialist", duty.DutyTitle);
        }

        [Fact]
        // Tests that assigning a new duty to an astronaut correctly closes their previous duty
        // by setting its DutyEndDate to the day before the new duty starts.
        public async Task Handle_SubsequentDuty_UpdatesPreviousDutyEndDate()
        {
            // Arrange
            var handler = new CreateAstronautDutyHandler(_mockContext.Object);
            var request = new CreateAstronautDuty
            {
                Name = "Existing Astronaut",
                Rank = "Commander",
                DutyTitle = "Mission Commander",
                DutyStartDate = new DateTime(2024, 6, 1)
            };

            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "Existing Astronaut" });
            var personId = await _connection.ExecuteScalarAsync<int>("SELECT Id FROM Person WHERE Name = 'Existing Astronaut'");

            await _connection.ExecuteAsync(@"
                INSERT INTO AstronautDetail (PersonId, CurrentRank, CurrentDutyTitle, CareerStartDate)
                VALUES (@PersonId, 'Captain', 'Pilot', @Date)",
                new { PersonId = personId, Date = new DateTime(2023, 1, 1) });

            await _connection.ExecuteAsync(@"
                INSERT INTO AstronautDuty (PersonId, Rank, DutyTitle, DutyStartDate)
                VALUES (@PersonId, 'Captain', 'Pilot', @Date)",
                new { PersonId = personId, Date = new DateTime(2023, 1, 1) });

            // Act
            var result = await handler.Handle(request, CancellationToken.None);

            // Assert
            Assert.True(result.Success);

            var previousDuty = await _connection.QueryFirstOrDefaultAsync<AstronautDuty>("SELECT * FROM AstronautDuty WHERE DutyTitle = 'Pilot'");
            Assert.NotNull(previousDuty);
            Assert.NotNull(previousDuty.DutyEndDate);
            Assert.Equal(new DateTime(2024, 5, 31).Date, previousDuty.DutyEndDate.Value.Date);

            var detail = await _connection.QueryFirstOrDefaultAsync<AstronautDetail>("SELECT * FROM AstronautDetail");
            Assert.NotNull(detail);
            Assert.Equal("Commander", detail.CurrentRank);
        }

        [Fact]
        // Tests that assigning a "RETIRED" duty title correctly sets the astronaut's CareerEndDate
        // in their AstronautDetail record.
        public async Task Handle_RetirementDuty_SetsCareerEndDate()
        {
            // Arrange
            var handler = new CreateAstronautDutyHandler(_mockContext.Object);
            var request = new CreateAstronautDuty
            {
                Name = "Retiring Astronaut",
                Rank = "Colonel",
                DutyTitle = "RETIRED",
                DutyStartDate = new DateTime(2024, 12, 31)
            };

            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "Retiring Astronaut" });
            var personId = await _connection.ExecuteScalarAsync<int>("SELECT Id FROM Person WHERE Name = 'Retiring Astronaut'");

            await _connection.ExecuteAsync(@"
                INSERT INTO AstronautDetail (PersonId, CurrentRank, CurrentDutyTitle, CareerStartDate)
                VALUES (@PersonId, 'Captain', 'Pilot', @Date)",
                new { PersonId = personId, Date = new DateTime(2020, 1, 1) });

            // Act
            var result = await handler.Handle(request, CancellationToken.None);

            // Assert
            Assert.True(result.Success);

            var detail = await _connection.QueryFirstOrDefaultAsync<AstronautDetail>("SELECT * FROM AstronautDetail");
            Assert.NotNull(detail);
            Assert.Equal("RETIRED", detail.CurrentDutyTitle);
            Assert.NotNull(detail.CareerEndDate);
            Assert.Equal(new DateTime(2024, 12, 30).Date, detail.CareerEndDate.Value.Date);
        }

        [Fact]
        // Tests that attempting to assign a duty to a non-existent person returns a NotFound (404) result.
        public async Task Handle_PersonNotFound_ReturnsNotFoundResult()
        {
            // Arrange
            var handler = new CreateAstronautDutyHandler(_mockContext.Object);
            var request = new CreateAstronautDuty
            {
                Name = "Nonexistent Person",
                Rank = "Captain",
                DutyTitle = "Pilot",
                DutyStartDate = new DateTime(2024, 1, 1)
            };

            // Act
            var result = await handler.Handle(request, CancellationToken.None);

            // Assert
            Assert.False(result.Success);
            Assert.Equal((int)HttpStatusCode.NotFound, result.ResponseCode);
        }

        [Fact]
        public async Task Handle_ExistingRetiredAstronaut_UpdatesToNewRetirementDate()
        {
            // Arrange
            var handler = new CreateAstronautDutyHandler(_mockContext.Object);
            var request = new CreateAstronautDuty
            {
                Name = "Re-retiring Astronaut",
                Rank = "Colonel",
                DutyTitle = "RETIRED",
                DutyStartDate = new DateTime(2025, 6, 1)
            };

            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "Re-retiring Astronaut" });
            var personId = await _connection.ExecuteScalarAsync<int>("SELECT Id FROM Person WHERE Name = 'Re-retiring Astronaut'");

            await _connection.ExecuteAsync(@"
                INSERT INTO AstronautDetail (PersonId, CurrentRank, CurrentDutyTitle, CareerStartDate, CareerEndDate)
                VALUES (@PersonId, 'Colonel', 'RETIRED', @StartDate, @EndDate)",
                new { PersonId = personId, StartDate = new DateTime(2020, 1, 1), EndDate = new DateTime(2024, 12, 31) });

            // Act
            var result = await handler.Handle(request, CancellationToken.None);

            // Assert
            Assert.True(result.Success);

            var detail = await _connection.QueryFirstOrDefaultAsync<AstronautDetail>("SELECT * FROM AstronautDetail");
            Assert.NotNull(detail);
            Assert.NotNull(detail.CareerEndDate);
            Assert.Equal(new DateTime(2025, 5, 31).Date, detail.CareerEndDate.Value.Date);
        }
    }

    public class CreateAstronautDutyPreProcessorTests : IDisposable
    {
        private readonly Mock<StargateContext> _mockContext;
        private readonly SqliteConnection _connection;

        public CreateAstronautDutyPreProcessorTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            _connection.Execute(@"
                CREATE TABLE Person (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL
                );
                CREATE TABLE AstronautDuty (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    PersonId INTEGER NOT NULL,
                    Rank TEXT NOT NULL,
                    DutyTitle TEXT NOT NULL,
                    DutyStartDate TEXT NOT NULL,
                    DutyEndDate TEXT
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
        // Tests that the pre-processor allows a valid duty assignment request.
        public async Task Process_ValidRequest_DoesNotThrowException()
        {
            // Arrange
            var preprocessor = new CreateAstronautDutyPreProcessor(_mockContext.Object);
            var request = new CreateAstronautDuty
            {
                Name = "Valid Person",
                Rank = "Captain",
                DutyTitle = "Pilot",
                DutyStartDate = new DateTime(2024, 1, 1)
            };

            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "Valid Person" });

            // Act & Assert
            await preprocessor.Process(request, CancellationToken.None);
        }

        [Fact]
        // Tests that the pre-processor throws a BadHttpRequestException if the person does not exist.
        public async Task Process_PersonNotFound_ThrowsBadHttpRequestException()
        {
            // Arrange
            var preprocessor = new CreateAstronautDutyPreProcessor(_mockContext.Object);
            var request = new CreateAstronautDuty { Name = "Nonexistent Person", Rank = "C", DutyTitle = "P", DutyStartDate = DateTime.Now };

            // Act & Assert
            await Assert.ThrowsAsync<BadHttpRequestException>(() => preprocessor.Process(request, CancellationToken.None));
        }

        [Fact]
        // Tests that the pre-processor throws a BadHttpRequestException if a duty with the same details
        // already exists for the person, preventing duplicates.
        public async Task Process_DuplicateDuty_ThrowsBadHttpRequestException()
        {
            // Arrange
            var preprocessor = new CreateAstronautDutyPreProcessor(_mockContext.Object);
            var request = new CreateAstronautDuty { Name = "Astronaut", Rank = "C", DutyTitle = "P", DutyStartDate = DateTime.Now };

            await _connection.ExecuteAsync("INSERT INTO Person (Name) VALUES (@Name)", new { Name = "Astronaut" });
            var personId = await _connection.ExecuteScalarAsync<int>("SELECT Id FROM Person WHERE Name = 'Astronaut'");

            await _connection.ExecuteAsync(@"
                INSERT INTO AstronautDuty (PersonId, Rank, DutyTitle, DutyStartDate)
                VALUES (@PersonId, 'C', 'P', @Date)",
                new { PersonId = personId, Date = request.DutyStartDate });

            // Act & Assert
            await Assert.ThrowsAsync<BadHttpRequestException>(() => preprocessor.Process(request, CancellationToken.None));
        }
    }
}
