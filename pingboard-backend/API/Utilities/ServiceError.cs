namespace API.Utilities
{
    // Describes why a service call failed. The controller turns it into an HTTP error response.
    public record ServiceError(int StatusCode, string Message)
    {
        public static ServiceError BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);

        public static ServiceError Unauthorized(string message) => new(StatusCodes.Status401Unauthorized, message);

        // The user is known but not allowed to do this (e.g. a Member trying to rename a workspace).
        public static ServiceError Forbidden(string message) => new(StatusCodes.Status403Forbidden, message);

        public static ServiceError NotFound(string message) => new(StatusCodes.Status404NotFound, message);

        public static ServiceError Conflict(string message) => new(StatusCodes.Status409Conflict, message);
    }
}
