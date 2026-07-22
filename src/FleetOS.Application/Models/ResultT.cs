namespace FleetOS.Application.Models;

public class Result<T> : Result
{
    public T? Data { get; init; }

    public static Result<T> Ok(
        T data,
        string message = "")
    {
        return new()
        {
            Success = true,
            Status = ResultStatus.Success,
            Message = message,
            Data = data
        };
    }

    public new static Result<T> Failure(
        string message)
    {
        return new()
        {
            Success = false,
            Status = ResultStatus.Failure,
            Message = message
        };
    }

    public static Result<T> Information(
        T? data,
        string message)
    {
        return new()
        {
            Success = true,
            Status = ResultStatus.Information,
            Message = message,
            Data = data
        };
    }

    public static Result<T> Warning(
        T? data,
        string message)
    {
        return new()
        {
            Success = true,
            Status = ResultStatus.Warning,
            Message = message,
            Data = data
        };
    }
}