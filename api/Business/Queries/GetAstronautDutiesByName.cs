using Dapper;
using MediatR;
using StargateAPI.Business.Data;
using StargateAPI.Business.Dtos;
using StargateAPI.Controllers;

namespace StargateAPI.Business.Queries
{
    public class GetAstronautDutiesByName : IRequest<GetAstronautDutiesByNameResult>
    {
        public string Name { get; set; } = string.Empty;
    }

    public class GetAstronautDutiesByNameHandler : IRequestHandler<GetAstronautDutiesByName, GetAstronautDutiesByNameResult>
    {
        private readonly StargateContext _context;

        public GetAstronautDutiesByNameHandler(StargateContext context)
        {
            _context = context;
        }

        public async Task<GetAstronautDutiesByNameResult> Handle(GetAstronautDutiesByName request, CancellationToken cancellationToken)
        {

            var result = new GetAstronautDutiesByNameResult();

            // Define a parameterized query to prevent SQL injection.
            var query = "SELECT a.Id as PersonId, a.Name, b.CurrentRank, b.CurrentDutyTitle, b.CareerStartDate, b.CareerEndDate FROM [Person] a LEFT JOIN [AstronautDetail] b on b.PersonId = a.Id WHERE @Name = a.Name";

            // Use CommandDefinition to pass the CancellationToken to Dapper for request cancellation.
            // Passing the parameters object here ensures that Dapper binds them safely, maintaining protection against SQL injection.
            var command = new CommandDefinition(query, new { request.Name }, cancellationToken: cancellationToken);
            var person = await _context.Connection.QueryFirstOrDefaultAsync<PersonAstronaut>(command);

            result.Person = person;

            // If person is found, retrieve their duties.
            if (person is not null)
            {
                // Define a parameterized query to prevent SQL injection.
                query = "SELECT * FROM [AstronautDuty] WHERE @PersonId = PersonId Order By DutyStartDate Desc";

                // Use CommandDefinition to pass the CancellationToken to Dapper for request cancellation.
                // Passing the parameters object here ensures that Dapper binds them safely, maintaining protection against SQL injection.
                var dutiesCommand = new CommandDefinition(query, new { person.PersonId }, cancellationToken: cancellationToken);
                var duties = await _context.Connection.QueryAsync<AstronautDuty>(dutiesCommand);

                result.AstronautDuties = duties.ToList();
            }

            return result;
        }
    }

    public class GetAstronautDutiesByNameResult : BaseResponse
    {
        // Allow Person to be nullable to handle cases where the person is not found.
        public PersonAstronaut? Person { get; set; }
        public List<AstronautDuty> AstronautDuties { get; set; } = new List<AstronautDuty>();
    }
}
