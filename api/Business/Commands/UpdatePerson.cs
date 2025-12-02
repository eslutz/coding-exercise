using MediatR;
using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Data;
using StargateAPI.Controllers;
using System.Net;

namespace StargateAPI.Business.Commands
{
    // Created UpdatePerson to support the "Add/update a person by name" requirement, specifically allowing a person's name to be updated.
    public class UpdatePerson : IRequest<UpdatePersonResult>
    {
        public required string CurrentName { get; set; } = string.Empty;
        public required string NewName { get; set; } = string.Empty;
    }

    public class UpdatePersonHandler : IRequestHandler<UpdatePerson, UpdatePersonResult>
    {
        private readonly StargateContext _context;

        public UpdatePersonHandler(StargateContext context)
        {
            _context = context;
        }

        public async Task<UpdatePersonResult> Handle(UpdatePerson request, CancellationToken cancellationToken)
        {
            var person = await _context.People.FirstOrDefaultAsync(z => z.Name == request.CurrentName, cancellationToken: cancellationToken);

            if (person is null)
            {
                return new UpdatePersonResult()
                {
                    Success = false,
                    Message = "Person not found",
                    ResponseCode = (int)HttpStatusCode.NotFound
                };
            }

            var existingPersonWithNewName = await _context.People.FirstOrDefaultAsync(z => z.Name == request.NewName, cancellationToken: cancellationToken);
            if (existingPersonWithNewName is not null)
            {
                // Return conflict if a person with the new name already exists (Rule 1).
                return new UpdatePersonResult()
                {
                    Success = false,
                    Message = $"Person with name '{request.NewName}' already exists",
                    ResponseCode = (int)HttpStatusCode.Conflict
                };
            }

            person.Name = request.NewName;

            await _context.SaveChangesAsync(cancellationToken);

            return new UpdatePersonResult()
            {
                Id = person.Id
            };
        }
    }

    public class UpdatePersonResult : BaseResponse
    {
        public int Id { get; set; }
    }
}
