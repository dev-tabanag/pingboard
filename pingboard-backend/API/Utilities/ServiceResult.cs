namespace API.Utilities
{
    // What a service returns when it has no value to give back (e.g. delete, change password):
    // either success, or a ServiceError. Expected failures are returned, not thrown.
    public class ServiceResult
    {
        public ServiceError? Error { get; }

        public bool IsSuccess => Error is null;

        private ServiceResult(ServiceError? error)
        {
            Error = error;
        }

        public static ServiceResult Ok() => new(null);

        public static ServiceResult Fail(ServiceError error) => new(error);
    }

    // Same idea, for a service that returns a value on success.
    public class ServiceResult<T>
    {
        public T? Value { get; }

        public ServiceError? Error { get; }

        public bool IsSuccess => Error is null;

        private ServiceResult(T? value, ServiceError? error)
        {
            Value = value;
            Error = error;
        }

        public static ServiceResult<T> Ok(T value) => new(value, null);

        public static ServiceResult<T> Fail(ServiceError error) => new(default, error);
    }
}
