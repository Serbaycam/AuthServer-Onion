namespace AuthServer.Identity.Application.Wrappers;

public interface IServiceResponse
{
    bool Succeeded { get; }
}

public class ServiceResponse<T> : IServiceResponse
{
    public T Data { get; set; } = default!;
    public bool Succeeded { get; set; }
    public string? Message { get; set; }
    public List<string>? Errors { get; set; }

    public ServiceResponse()
    {
    }

    public ServiceResponse(T data, string? message = null)
    {
        Succeeded = true;
        Message = message;
        Data = data;
    }

    public ServiceResponse(string message)
    {
        Succeeded = false;
        Message = message;
    }

    public static ServiceResponse<T> Success(T data, string? message = null) => new(data, message);

    public static ServiceResponse<T> Fail(string message, List<string>? errors = null) => new()
    {
        Succeeded = false,
        Message = message,
        Errors = errors
    };
}
