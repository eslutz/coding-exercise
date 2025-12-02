using MediatR;
using Microsoft.AspNetCore.Mvc;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Queries;
using StargateAPI.Business.Services;
using System.Net;

namespace StargateAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class AstronautDutyController : ControllerBase
    {
        private readonly IMediator _mediator;
        // Inject process logging service to log API operations and errors.
        private readonly IProcessLogService _logService;

        public AstronautDutyController(IMediator mediator, IProcessLogService logService)
        {
            _mediator = mediator;
            _logService = logService;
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

                // Log successful operation with the astronaut name for monitoring purposes.
                await _logService.LogSuccessAsync("GetAstronautDutiesByName", $"Retrieved astronaut duties for: {name}", cancellationToken);

                return this.GetResponse(result);
            }
            catch (Exception ex)
            {
                // Log exception details including stack trace for debugging and monitoring.
                await _logService.LogExceptionAsync("GetAstronautDutiesByName", ex, cancellationToken);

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
            // Wrapped in try-catch to log both successful operations and exceptions via ProcessLogService.
            try
            {
                var result = await _mediator.Send(request, cancellationToken);

                // Log successful operation with the person name for monitoring purposes.
                await _logService.LogSuccessAsync("CreateAstronautDuty", $"Created astronaut duty for person: {request.Name}", cancellationToken);

                return this.GetResponse(result);
            }
            catch (Exception ex)
            {
                // Log exception details including stack trace for debugging and monitoring.
                await _logService.LogExceptionAsync("CreateAstronautDuty", ex, cancellationToken);

                return this.GetResponse(new BaseResponse()
                {
                    Message = ex.Message,
                    Success = false,
                    ResponseCode = (int)HttpStatusCode.InternalServerError
                });
            }
        }
    }
}
