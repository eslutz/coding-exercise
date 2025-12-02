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
    public class PersonController : ControllerBase
    {
        private readonly IMediator _mediator;
        // Inject process logging service to log API operations and errors.
        private readonly IProcessLogService _logService;

        public PersonController(IMediator mediator, IProcessLogService logService)
        {
            _mediator = mediator;
            _logService = logService;
        }

        [HttpGet("")]
        public async Task<IActionResult> GetPeople(CancellationToken cancellationToken)
        {
            // CancellationToken is passed to the mediator to support request cancellation.
            // This allows server resources to be freed if the client disconnects.
            try
            {
                var result = await _mediator.Send(new GetPeople()
                {

                }, cancellationToken);

                // Log successful operation with count of people retrieved for monitoring purposes.
                await _logService.LogSuccessAsync("GetPeople", $"Retrieved {result.People?.Count ?? 0} people", cancellationToken);

                return this.GetResponse(result);
            }
            catch (Exception ex)
            {
                // Log exception details including stack trace for debugging and monitoring.
                await _logService.LogExceptionAsync("GetPeople", ex, cancellationToken);

                return this.GetResponse(new BaseResponse()
                {
                    Message = ex.Message,
                    Success = false,
                    ResponseCode = (int)HttpStatusCode.InternalServerError
                });
            }
        }

        [HttpGet("{name}")]
        public async Task<IActionResult> GetPersonByName(string name, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _mediator.Send(new GetPersonByName()
                {
                    Name = name
                }, cancellationToken);

                // Log successful operation with the person name retrieved for monitoring purposes.
                await _logService.LogSuccessAsync("GetPersonByName", $"Retrieved person: {name}", cancellationToken);

                return this.GetResponse(result);
            }
            catch (Exception ex)
            {
                // Log exception details including stack trace for debugging and monitoring.
                await _logService.LogExceptionAsync("GetPersonByName", ex, cancellationToken);

                return this.GetResponse(new BaseResponse()
                {
                    Message = ex.Message,
                    Success = false,
                    ResponseCode = (int)HttpStatusCode.InternalServerError
                });
            }
        }

        [HttpPost("")]
        public async Task<IActionResult> CreatePerson([FromBody] string name, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _mediator.Send(new CreatePerson()
                {
                    Name = name
                }, cancellationToken);

                // Log successful operation with the person name and generated ID for monitoring purposes.
                await _logService.LogSuccessAsync("CreatePerson", $"Created person: {name} with ID: {result.Id}", cancellationToken);

                return this.GetResponse(result);
            }
            catch (Exception ex)
            {
                // Log exception details including stack trace for debugging and monitoring.
                await _logService.LogExceptionAsync("CreatePerson", ex, cancellationToken);

                return this.GetResponse(new BaseResponse()
                {
                    Message = ex.Message,
                    Success = false,
                    ResponseCode = (int)HttpStatusCode.InternalServerError
                });
            }

        }

        // Added to support the "Add/update a person by name" requirement, specifically allowing a person's name to be updated.
        [HttpPut("{name}")]
        public async Task<IActionResult> UpdatePerson(string name, [FromBody] string newName, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _mediator.Send(new UpdatePerson()
                {
                    CurrentName = name,
                    NewName = newName
                }, cancellationToken);

                // Log successful operation with old and new person names for monitoring purposes.
                await _logService.LogSuccessAsync("UpdatePerson", $"Updated person from {name} to {newName}", cancellationToken);

                return this.GetResponse(result);
            }
            catch (Exception ex)
            {
                // Log exception details including stack trace for debugging and monitoring.
                await _logService.LogExceptionAsync("UpdatePerson", ex, cancellationToken);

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
