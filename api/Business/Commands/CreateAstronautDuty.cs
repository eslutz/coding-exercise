using Dapper;
using MediatR;
using MediatR.Pipeline;
using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Data;
using StargateAPI.Controllers;
using System.Net;

namespace StargateAPI.Business.Commands
{
    public class CreateAstronautDuty : IRequest<CreateAstronautDutyResult>
    {
        public required string Name { get; set; }

        public required string Rank { get; set; }

        public required string DutyTitle { get; set; }

        public DateTime DutyStartDate { get; set; }
    }

    public class CreateAstronautDutyPreProcessor : IRequestPreProcessor<CreateAstronautDuty>
    {
        private readonly StargateContext _context;

        public CreateAstronautDutyPreProcessor(StargateContext context)
        {
            _context = context;
        }

        public async Task Process(CreateAstronautDuty request, CancellationToken cancellationToken)
        {
            // Check if the person exists in the database using Dapper
            var queryPerson = "SELECT 1 FROM [Person] WHERE Name = @Name";
            var commandPerson = new CommandDefinition(queryPerson, new { request.Name }, cancellationToken: cancellationToken);
            var personExists = await _context.Connection.ExecuteScalarAsync<bool>(commandPerson);
            if (!personExists) throw new BadHttpRequestException("Bad Request");

            // Check for duplicate duty entry to prevent data inconsistency
            var queryDuty = "SELECT 1 FROM [AstronautDuty] WHERE DutyTitle = @DutyTitle AND DutyStartDate = @DutyStartDate";
            var commandDuty = new CommandDefinition(queryDuty, new { request.DutyTitle, request.DutyStartDate }, cancellationToken: cancellationToken);
            var dutyExists = await _context.Connection.ExecuteScalarAsync<bool>(commandDuty);
            if (dutyExists) throw new BadHttpRequestException("Bad Request");
        }
    }

    public class CreateAstronautDutyHandler : IRequestHandler<CreateAstronautDuty, CreateAstronautDutyResult>
    {
        private readonly StargateContext _context;

        public CreateAstronautDutyHandler(StargateContext context)
        {
            _context = context;
        }
        public async Task<CreateAstronautDutyResult> Handle(CreateAstronautDuty request, CancellationToken cancellationToken)
        {
            // Retrieve the person record to link the duty
            var queryPerson = "SELECT * FROM [Person] WHERE Name = @Name";
            var commandPerson = new CommandDefinition(queryPerson, new { request.Name }, cancellationToken: cancellationToken);
            var person = await _context.Connection.QueryFirstOrDefaultAsync<Person>(commandPerson);

            if (person is null)
            {
                return new CreateAstronautDutyResult()
                {
                    Message = "Person not found",
                    Success = false,
                    ResponseCode = (int)HttpStatusCode.NotFound
                };
            }

            // Check if an astronaut detail record already exists for this person
            var queryDetail = "SELECT * FROM [AstronautDetail] WHERE PersonId = @PersonId";
            var commandDetail = new CommandDefinition(queryDetail, new { PersonId = person.Id }, cancellationToken: cancellationToken);
            var astronautDetail = await _context.Connection.QueryFirstOrDefaultAsync<AstronautDetail>(commandDetail);

            if (astronautDetail is null)
            {
                // Create a new astronaut detail record if one doesn't exist
                astronautDetail = new AstronautDetail();
                astronautDetail.PersonId = person.Id;
                astronautDetail.CurrentDutyTitle = request.DutyTitle;
                astronautDetail.CurrentRank = request.Rank;
                astronautDetail.CareerStartDate = request.DutyStartDate.Date;
                if (request.DutyTitle == "RETIRED")
                {
                    // Set the career end date to the day before the retirement duty starts (Rule 7).
                    astronautDetail.CareerEndDate = request.DutyStartDate.AddDays(-1).Date;
                }

                var insertDetail = @"INSERT INTO [AstronautDetail] (PersonId, CurrentDutyTitle, CurrentRank, CareerStartDate, CareerEndDate)
                                     VALUES (@PersonId, @CurrentDutyTitle, @CurrentRank, @CareerStartDate, @CareerEndDate)";
                var commandInsertDetail = new CommandDefinition(insertDetail, astronautDetail, cancellationToken: cancellationToken);
                await _context.Connection.ExecuteAsync(commandInsertDetail);
            }
            else
            {
                // Update existing astronaut detail with new duty information
                astronautDetail.CurrentDutyTitle = request.DutyTitle;
                astronautDetail.CurrentRank = request.Rank;
                if (request.DutyTitle == "RETIRED")
                {
                    astronautDetail.CareerEndDate = request.DutyStartDate.AddDays(-1).Date;
                }

                var updateDetail = @"UPDATE [AstronautDetail]
                                     SET CurrentDutyTitle = @CurrentDutyTitle, CurrentRank = @CurrentRank, CareerEndDate = @CareerEndDate
                                     WHERE Id = @Id";
                var commandUpdateDetail = new CommandDefinition(updateDetail, astronautDetail, cancellationToken: cancellationToken);
                await _context.Connection.ExecuteAsync(commandUpdateDetail);
            }

            // Find the most recent duty to close it out
            var queryLastDuty = @"SELECT * FROM [AstronautDuty]
                                  WHERE PersonId = @PersonId
                                  ORDER BY DutyStartDate DESC LIMIT 1";
            var commandLastDuty = new CommandDefinition(queryLastDuty, new { PersonId = person.Id }, cancellationToken: cancellationToken);
            var astronautDuty = await _context.Connection.QueryFirstOrDefaultAsync<AstronautDuty>(commandLastDuty);

            if (astronautDuty is not null)
            {
                // Set the end date of the previous duty to the day before the new duty starts
                astronautDuty.DutyEndDate = request.DutyStartDate.AddDays(-1).Date;
                var updateDuty = "UPDATE [AstronautDuty] SET DutyEndDate = @DutyEndDate WHERE Id = @Id";
                var commandUpdateDuty = new CommandDefinition(updateDuty, new { astronautDuty.DutyEndDate, astronautDuty.Id }, cancellationToken: cancellationToken);
                await _context.Connection.ExecuteAsync(commandUpdateDuty);
            }

            // Insert the new duty record into the history
            var queryInsertDuty = @"INSERT INTO [AstronautDuty] (PersonId, Rank, DutyTitle, DutyStartDate, DutyEndDate)
                                    VALUES (@PersonId, @Rank, @DutyTitle, @DutyStartDate, @DutyEndDate);
                                    SELECT last_insert_rowid()";
            var commandInsertDuty = new CommandDefinition(queryInsertDuty, new
            {
                PersonId = person.Id,
                request.Rank,
                request.DutyTitle,
                DutyStartDate = request.DutyStartDate.Date,
                DutyEndDate = (DateTime?)null
            }, cancellationToken: cancellationToken);

            var dutyId = await _context.Connection.ExecuteScalarAsync<int>(commandInsertDuty);

            return new CreateAstronautDutyResult()
            {
                Id = dutyId,
                Success = true,
                ResponseCode = (int)HttpStatusCode.OK
            };
        }
    }

    public class CreateAstronautDutyResult : BaseResponse
    {
        public int? Id { get; set; }
    }
}
