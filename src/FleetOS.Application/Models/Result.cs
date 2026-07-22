namespace FleetOS.Application.Models;

public class Result
{
    public bool Success { get; init; }

    public ResultStatus Status { get; init; }

    public string Message { get; init; } = string.Empty;

    public static Result Ok(
        string message = "")
    {
        return new()
        {
            Success = true,
            Status = ResultStatus.Success,
            Message = message
        };
    }

    public static Result Failure(
        string message)
    {
        return new()
        {
            Success = false,
            Status = ResultStatus.Failure,
            Message = message
        };
    }

    public static Result Information(
        string message)
    {
        return new()
        {
            Success = true,
            Status = ResultStatus.Information,
            Message = message
        };
    }

    public static Result Warning(
        string message)
    {
        return new()
        {
            Success = true,
            Status = ResultStatus.Warning,
            Message = message
        };
    }
}