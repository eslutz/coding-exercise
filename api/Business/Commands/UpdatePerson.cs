using Dapper;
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
            var queryPerson = "SELECT * FROM [Person] WHERE Name = @CurrentName";
            var commandPerson = new CommandDefinition(queryPerson, new { request.CurrentName }, cancellationToken: cancellationToken);
            var person = await _context.Connection.QueryFirstOrDefaultAsync<Person>(commandPerson);

            if (person is null)
            {
                return new UpdatePersonResult()
                {
                    Success = false,
                    Message = "Person not found",
                    ResponseCode = (int)HttpStatusCode.NotFound
                };
            }

            var queryExisting = "SELECT 1 FROM [Person] WHERE Name = @NewName";
            var commandExisting = new CommandDefinition(queryExisting, new { request.NewName }, cancellationToken: cancellationToken);
            var exists = await _context.Connection.ExecuteScalarAsync<bool>(commandExisting);

            if (exists)
            {
                // Return conflict if a person with the new name already exists (Rule 1).
                return new UpdatePersonResult()
                {
                    Success = false,
                    Message = $"Person with name '{request.NewName}' already exists",
                    ResponseCode = (int)HttpStatusCode.Conflict
                };
            }

            var updateQuery = "UPDATE [Person] SET Name = @NewName WHERE Id = @Id";
            var updateCommand = new CommandDefinition(updateQuery, new { request.NewName, person.Id }, cancellationToken: cancellationToken);
            await _context.Connection.ExecuteAsync(updateCommand);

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
