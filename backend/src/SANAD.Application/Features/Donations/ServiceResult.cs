namespace SANAD.Application.Features.Donations;

public sealed class ServiceResult<T>
{
    private ServiceResult(ServiceStatus status, T? value, string? error)
    {
        Status = status;
        Value = value;
        Error = error;
    }

    public ServiceStatus Status { get; }
    public T? Value { get; }
    public string? Error { get; }
    public bool Succeeded => Status == ServiceStatus.Ok;

    public static ServiceResult<T> Ok(T value) => new(ServiceStatus.Ok, value, null);

    public static ServiceResult<T> Failure(ServiceStatus status, string error) => new(status, default, error);
}
