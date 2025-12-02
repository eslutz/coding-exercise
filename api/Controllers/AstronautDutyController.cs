using MediatR;
using Microsoft.AspNetCore.Mvc;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Queries;
using System.Net;

namespace StargateAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class AstronautDutyController : ControllerBase
    {
        private readonly IMediator _mediator;
        public AstronautDutyController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("{name}")]
        public async Task<IActionResult> GetAstronautDutiesByName(string name, CancellationToken cancellationToken)
        {
            // CancellationToken is passed to the mediator to support request cancellation.
            // This allows server resources to be freed if the client disconnects.
            try
            {
                // Corrected the query type from GetPersonByName to GetAstronautDutiesByName to match the endpoint's purpose.
                var result = await _mediator.Send(new GetAstronautDutiesByName()
                {
                    Name = name
                }, cancellationToken);

                return this.GetResponse(result);
            }
            catch (Exception ex)
            {
                return this.GetResponse(new BaseResponse()
                {
                    Message = ex.Message,
                    Success = false,
                    ResponseCode = (int)HttpStatusCode.InternalServerError
                });
            }
        }

        [HttpPost("")]
        public async Task<IActionResult> CreateAstronautDuty([FromBody] CreateAstronautDuty request, CancellationToken cancellationToken)
        {
            // CancellationToken is passed to the mediator to support request cancellation.
            // This allows server resources to be freed if the client disconnects.
            var result = await _mediator.Send(request, cancellationToken);
            return this.GetResponse(result);
        }
    }
}
