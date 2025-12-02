using Dapper;
using MediatR;
using MediatR.Pipeline;
using StargateAPI.Business.Data;
using StargateAPI.Controllers;

namespace StargateAPI.Business.Commands
{
    public class CreatePerson : IRequest<CreatePersonResult>
    {
        public required string Name { get; set; } = string.Empty;
    }

    public class CreatePersonPreProcessor : IRequestPreProcessor<CreatePerson>
    {
        private readonly StargateContext _context;
        public CreatePersonPreProcessor(StargateContext context)
        {
            _context = context;
        }
        public async Task Process(CreatePerson request, CancellationToken cancellationToken)
        {
            var query = "SELECT 1 FROM [Person] WHERE Name = @Name";
            var command = new CommandDefinition(query, new { request.Name }, cancellationToken: cancellationToken);
            var exists = await _context.Connection.ExecuteScalarAsync<bool>(command);

            if (exists) throw new BadHttpRequestException("Bad Request");
        }
    }

    public class CreatePersonHandler : IRequestHandler<CreatePerson, CreatePersonResult>
    {
        private readonly StargateContext _context;

        public CreatePersonHandler(StargateContext context)
        {
            _context = context;
        }
        public async Task<CreatePersonResult> Handle(CreatePerson request, CancellationToken cancellationToken)
        {
            var query = "INSERT INTO [Person] (Name) VALUES (@Name); SELECT last_insert_rowid();";
            var command = new CommandDefinition(query, new { request.Name }, cancellationToken: cancellationToken);
            var id = await _context.Connection.ExecuteScalarAsync<int>(command);

            return new CreatePersonResult()
            {
                Id = id
            };
        }
    }

    public class CreatePersonResult : BaseResponse
    {
        public int Id { get; set; }
    }
}
