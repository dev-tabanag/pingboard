using API.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace API.Controllers
{
    public abstract class ApiControllerBase : ControllerBase
    {
        // Turns a ServiceError into a ProblemDetails response with the matching status code.
        protected ObjectResult ErrorResponse(ServiceError error)
        {
            return Problem(
                detail: error.Message,
                statusCode: error.StatusCode,
                title: ReasonPhrases.GetReasonPhrase(error.StatusCode));
        }
    }
}
