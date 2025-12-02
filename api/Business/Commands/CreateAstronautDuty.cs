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
            // Switched to FirstOrDefaultAsync to support asynchronous execution and cancellation.
            // This allows the thread to be released during the database call, improving scalability.
            // MediatR awaits this task, so the pipeline behavior remains correct.
            var person = await _context.People.AsNoTracking().FirstOrDefaultAsync(z => z.Name == request.Name, cancellationToken);
            if (person is null) throw new BadHttpRequestException("Bad Request");

            // Switched to FirstOrDefaultAsync to support asynchronous execution and cancellation.
            // This allows the thread to be released during the database call, improving scalability.
            // MediatR awaits this task, so the pipeline behavior remains correct.
            var verifyNoPreviousDuty = await _context.AstronautDuties.FirstOrDefaultAsync(z => z.DutyTitle == request.DutyTitle && z.DutyStartDate == request.DutyStartDate, cancellationToken);
            if (verifyNoPreviousDuty is not null) throw new BadHttpRequestException("Bad Request");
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
            // Switched to Entity Framework Core to retrieve the person for safer data access and consistency.
            // This is safer as it avoids raw SQL strings and potential injection vulnerabilities.
            var person = await _context.People.FirstOrDefaultAsync(p => p.Name == request.Name, cancellationToken: cancellationToken);

            // Added null check to prevent crash if person is not found.
            if (person is null)
            {
                return new CreateAstronautDutyResult()
                {
                    Message = "Person not found",
                    Success = false,
                    ResponseCode = (int)HttpStatusCode.NotFound
                };
            }

            // Switched to Entity Framework Core to retrieve the astronaut detail for safer data access and consistency.
            // This is safer as it avoids raw SQL strings and potential injection vulnerabilities.
            var astronautDetail = await _context.AstronautDetails.FirstOrDefaultAsync(ad => ad.PersonId == person.Id, cancellationToken: cancellationToken);

            if (astronautDetail is null)
            {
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

                await _context.AstronautDetails.AddAsync(astronautDetail, cancellationToken);

            }
            else
            {
                astronautDetail.CurrentDutyTitle = request.DutyTitle;
                astronautDetail.CurrentRank = request.Rank;
                if (request.DutyTitle == "RETIRED")
                {
                    astronautDetail.CareerEndDate = request.DutyStartDate.AddDays(-1).Date;
                }
                _context.AstronautDetails.Update(astronautDetail);
            }

            // Switched to Entity Framework Core to retrieve the most recent duty for safer data access and consistency.
            // This is safer as it avoids raw SQL strings and potential injection vulnerabilities.
            var astronautDuty = await _context.AstronautDuties
                .Where(d => d.PersonId == person.Id)
                .OrderByDescending(d => d.DutyStartDate)
                .FirstOrDefaultAsync(cancellationToken: cancellationToken);

            if (astronautDuty is not null)
            {
                astronautDuty.DutyEndDate = request.DutyStartDate.AddDays(-1).Date;
                _context.AstronautDuties.Update(astronautDuty);
            }

            var newAstronautDuty = new AstronautDuty()
            {
                PersonId = person.Id,
                Rank = request.Rank,
                DutyTitle = request.DutyTitle,
                DutyStartDate = request.DutyStartDate.Date,
                DutyEndDate = null
            };

            await _context.AstronautDuties.AddAsync(newAstronautDuty, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return new CreateAstronautDutyResult()
            {
                Id = newAstronautDuty.Id
            };
        }
    }

    public class CreateAstronautDutyResult : BaseResponse
    {
        public int? Id { get; set; }
    }
}
