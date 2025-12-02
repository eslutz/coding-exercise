using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using System.Data.Common;

namespace StargateAPI.Tests
{
    public class CreateAstronautDutyBusinessLogicTests : IDisposable
    {
        private readonly DbConnection _connection;
        private readonly StargateContext _context;

        public CreateAstronautDutyBusinessLogicTests()
        {
            _connection = new SqliteConnection("Filename=:memory:");
            _connection.Open();

            var contextOptions = new DbContextOptionsBuilder<StargateContext>()
                .UseSqlite(_connection)
                .Options;

            _context = new StargateContext(contextOptions);
            _context.Database.EnsureCreated();
        }

        public void Dispose() => _connection.Dispose();

        [Fact]
        // Tests a complex scenario where an astronaut has multiple duty changes over time.
        // Verifies that each new duty correctly closes the previous one, maintaining a contiguous history.
        public async Task Handle_MultipleDutyChanges_ClosePreviousDutiesCorrectly()
        {
            // Arrange
            var person = new Person { Name = "Career Astronaut" };
            _context.People.Add(person);
            _context.SaveChanges();

            var handler = new CreateAstronautDutyHandler(_context);

            // Act - Create three duties in sequence
            await handler.Handle(new CreateAstronautDuty
            {
                Name = "Career Astronaut",
                Rank = "Lieutenant",
                DutyTitle = "Navigator",
                DutyStartDate = new DateTime(2020, 1, 1)
            }, CancellationToken.None);

            await handler.Handle(new CreateAstronautDuty
            {
                Name = "Career Astronaut",
                Rank = "Captain",
                DutyTitle = "Pilot",
                DutyStartDate = new DateTime(2022, 1, 1)
            }, CancellationToken.None);

            await handler.Handle(new CreateAstronautDuty
            {
                Name = "Career Astronaut",
                Rank = "Commander",
                DutyTitle = "Mission Commander",
                DutyStartDate = new DateTime(2024, 1, 1)
            }, CancellationToken.None);

            // Assert
            var duties = await _context.AstronautDuties
                .Where(d => d.PersonId == person.Id)
                .OrderBy(d => d.DutyStartDate)
                .ToListAsync();

            Assert.Equal(3, duties.Count);

            // First duty should be closed
            Assert.Equal("Navigator", duties[0].DutyTitle);
            Assert.NotNull(duties[0].DutyEndDate);
            Assert.Equal(new DateTime(2021, 12, 31).Date, duties[0].DutyEndDate);

            // Second duty should be closed
            Assert.Equal("Pilot", duties[1].DutyTitle);
            Assert.NotNull(duties[1].DutyEndDate);
            Assert.Equal(new DateTime(2023, 12, 31).Date, duties[1].DutyEndDate);

            // Third duty should be open
            Assert.Equal("Mission Commander", duties[2].DutyTitle);
            Assert.Null(duties[2].DutyEndDate);

            // Career start date should be from first duty
            var details = await _context.AstronautDetails.FirstOrDefaultAsync(ad => ad.PersonId == person.Id);
            Assert.NotNull(details);
            Assert.Equal(new DateTime(2020, 1, 1).Date, details.CareerStartDate);
            Assert.Null(details.CareerEndDate);
        }

        [Fact]
        // Tests that when an astronaut retires after a series of duties, the career end date is correctly set
        // to the day before the retirement duty starts, and the last active duty is closed.
        public async Task Handle_RetirementAfterMultipleDuties_SetsCorrectCareerEndDate()
        {
            // Arrange
            var person = new Person { Name = "Retiring Astronaut" };
            _context.People.Add(person);
            _context.SaveChanges();

            var handler = new CreateAstronautDutyHandler(_context);

            // Act - Create career and retire
            await handler.Handle(new CreateAstronautDuty
            {
                Name = "Retiring Astronaut",
                Rank = "Captain",
                DutyTitle = "Pilot",
                DutyStartDate = new DateTime(2020, 1, 1)
            }, CancellationToken.None);

            await handler.Handle(new CreateAstronautDuty
            {
                Name = "Retiring Astronaut",
                Rank = "Colonel",
                DutyTitle = "RETIRED",
                DutyStartDate = new DateTime(2025, 1, 1)
            }, CancellationToken.None);

            // Assert
            var details = await _context.AstronautDetails.FirstOrDefaultAsync(ad => ad.PersonId == person.Id);
            Assert.NotNull(details);
            Assert.Equal("RETIRED", details.CurrentDutyTitle);
            Assert.NotNull(details.CareerEndDate);
            Assert.Equal(new DateTime(2024, 12, 31).Date, details.CareerEndDate);

            var lastActiveDuty = await _context.AstronautDuties
                .Where(d => d.PersonId == person.Id && d.DutyTitle != "RETIRED")
                .OrderByDescending(d => d.DutyStartDate)
                .FirstOrDefaultAsync();

            Assert.NotNull(lastActiveDuty);
            Assert.NotNull(lastActiveDuty.DutyEndDate);
            Assert.Equal(new DateTime(2024, 12, 31).Date, lastActiveDuty.DutyEndDate);
        }

        [Fact]
        // Tests that two different people can start different duties on the same date without conflict.
        public async Task Handle_SameStartDate_DifferentDuty_ProcessesSuccessfully()
        {
            // Arrange
            var person1 = new Person { Name = "Person 1" };
            var person2 = new Person { Name = "Person 2" };
            _context.People.AddRange(person1, person2);
            _context.SaveChanges();

            var handler = new CreateAstronautDutyHandler(_context);
            var startDate = new DateTime(2024, 1, 1);

            // Act - Same start date but different duties
            var result1 = await handler.Handle(new CreateAstronautDuty
            {
                Name = "Person 1",
                Rank = "Captain",
                DutyTitle = "Pilot",
                DutyStartDate = startDate
            }, CancellationToken.None);

            var result2 = await handler.Handle(new CreateAstronautDuty
            {
                Name = "Person 2",
                Rank = "Captain",
                DutyTitle = "Navigator",
                DutyStartDate = startDate
            }, CancellationToken.None);

            // Assert
            Assert.True(result1.Success);
            Assert.True(result2.Success);
            Assert.NotEqual(result1.Id, result2.Id);
        }

        [Fact]
        // Tests that the cancellation token is correctly accepted by the handler, ensuring async operations
        // respect the cancellation request (though in this unit test we just verify it doesn't crash).
        public async Task Handle_CancellationToken_PropagatedThroughCalls()
        {
            // Arrange
            var person = new Person { Name = "Test Person" };
            _context.People.Add(person);
            _context.SaveChanges();

            var handler = new CreateAstronautDutyHandler(_context);
            var cts = new CancellationTokenSource();
            var request = new CreateAstronautDuty
            {
                Name = "Test Person",
                Rank = "Captain",
                DutyTitle = "Pilot",
                DutyStartDate = new DateTime(2024, 1, 1)
            };

            // Act & Assert - Should complete without throwing
            var result = await handler.Handle(request, cts.Token);
            Assert.True(result.Success);
        }
    }

    public class DataIntegrityTests : IDisposable
    {
        private readonly DbConnection _connection;
        private readonly StargateContext _context;

        public DataIntegrityTests()
        {
            _connection = new SqliteConnection("Filename=:memory:");
            _connection.Open();

            var contextOptions = new DbContextOptionsBuilder<StargateContext>()
                .UseSqlite(_connection)
                .Options;

            _context = new StargateContext(contextOptions);
            _context.Database.EnsureCreated();
        }

        public void Dispose() => _connection.Dispose();

        [Fact]
        // Tests that creating a person successfully persists the record to the database
        // and that the retrieved record matches the input.
        public async Task CreatePerson_WithValidName_PersistsToDatabase()
        {
            // Arrange
            var handler = new CreatePersonHandler(_context);

            // Act
            var result = await handler.Handle(new CreatePerson { Name = "John Doe" }, CancellationToken.None);

            // Assert
            var savedPerson = await _context.People.FirstOrDefaultAsync(p => p.Id == result.Id);
            Assert.NotNull(savedPerson);
            Assert.Equal("John Doe", savedPerson.Name);
            Assert.Equal(result.Id, savedPerson.Id);
        }

        [Fact]
        // Tests that updating a person's name does not change their unique ID
        // and that no duplicate records are created during the update.
        public async Task UpdatePerson_PreservesPersonId()
        {
            // Arrange
            var person = new Person { Name = "Original Name" };
            _context.People.Add(person);
            _context.SaveChanges();
            var originalId = person.Id;
            _context.ChangeTracker.Clear(); // Clear tracker to ensure fresh read

            var handler = new UpdatePersonHandler(_context);

            // Act
            var result = await handler.Handle(new UpdatePerson
            {
                CurrentName = "Original Name",
                NewName = "Updated Name"
            }, CancellationToken.None);

            // Assert
            Assert.Equal(originalId, result.Id);
            var updatedPerson = await _context.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == originalId);
            Assert.NotNull(updatedPerson);
            Assert.Equal("Updated Name", updatedPerson.Name);
            var count = await _context.People.CountAsync();
            Assert.Equal(1, count);
        }

        [Fact]
        // Tests that an astronaut has only one AstronautDetail record, even after multiple duty assignments.
        // The detail record should reflect the most current status.
        public async Task CreateAstronautDuty_CreatesOnlyOneAstronautDetail()
        {
            // Arrange
            var person = new Person { Name = "Astronaut" };
            _context.People.Add(person);
            _context.SaveChanges();

            var handler = new CreateAstronautDutyHandler(_context);

            // Act - Create multiple duties
            await handler.Handle(new CreateAstronautDuty
            {
                Name = "Astronaut",
                Rank = "Lieutenant",
                DutyTitle = "Pilot",
                DutyStartDate = new DateTime(2020, 1, 1)
            }, CancellationToken.None);

            await handler.Handle(new CreateAstronautDuty
            {
                Name = "Astronaut",
                Rank = "Captain",
                DutyTitle = "Commander",
                DutyStartDate = new DateTime(2022, 1, 1)
            }, CancellationToken.None);

            // Assert - Should have exactly one AstronautDetail
            var detailsCount = await _context.AstronautDetails.CountAsync(ad => ad.PersonId == person.Id);
            Assert.Equal(1, detailsCount);

            var detail = await _context.AstronautDetails.FirstAsync(ad => ad.PersonId == person.Id);
            Assert.Equal("Captain", detail.CurrentRank);
            Assert.Equal("Commander", detail.CurrentDutyTitle);
        }

        [Fact]
        // Tests that date-time inputs for duties are correctly trimmed to just the date component (midnight),
        // ignoring any time information provided in the request.
        public async Task CreateAstronautDuty_DatesTrimmedToDate()
        {
            // Arrange
            var person = new Person { Name = "Astronaut" };
            _context.People.Add(person);
            _context.SaveChanges();

            var handler = new CreateAstronautDutyHandler(_context);
            var startDateTime = new DateTime(2024, 1, 1, 14, 30, 45);

            // Act
            await handler.Handle(new CreateAstronautDuty
            {
                Name = "Astronaut",
                Rank = "Captain",
                DutyTitle = "Pilot",
                DutyStartDate = startDateTime
            }, CancellationToken.None);

            // Assert
            var duty = await _context.AstronautDuties.FirstAsync(d => d.PersonId == person.Id);
            Assert.Equal(new DateTime(2024, 1, 1).Date, duty.DutyStartDate);
            Assert.Equal(TimeSpan.Zero, duty.DutyStartDate.TimeOfDay);

            var detail = await _context.AstronautDetails.FirstAsync(ad => ad.PersonId == person.Id);
            Assert.Equal(new DateTime(2024, 1, 1).Date, detail.CareerStartDate);
            Assert.Equal(TimeSpan.Zero, detail.CareerStartDate.TimeOfDay);
        }
    }
}
