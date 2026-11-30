using TravelManagement.Api.DTOs;

namespace TravelManagement.Api.Services;

// Pre-defined fixed types of result a service can give in response (used everwhere)
public enum ServiceResultType
{   
    Success,        // 200
    BadRequest,     // 400  
    NotFound,       // 404
    Forbidden,      // 403
    Unauthorized    // 401
}

public class ServiceResult<T>
{
    // these 4 fields helps the service class to make a container which stores the appropriate response for the controller to understand the response 
    
    // ResultType is the TypeofResponse from ServiceResultType Enum
    // Data is the variable in which the actual fetched Data will be stored
    // ErrorMessage is the variable where the ErrorMessage from API response is stored
    // ErrorDetails is where the extra details about Error is stored.
    public ServiceResultType ResultType { get; set; } = ServiceResultType.Success;  // used to store the result type of the response from the ResultType Enums 
    public T? Data { get; set; }                                                    // stores the fetched Data in any generic format it came with
    public string? ErrorMessage { get; set; }                                       // stores the Error Message 
    public object? ErrorDetails { get; set; }


    // these are the simple Checks for true and false, // // Simple true/false checks on the container/box label.
    // Service build these to check which response came as a result, so it can put it inside the container/box and we can return whats appropriate
    public bool IsSuccess => ResultType == ServiceResultType.Success;
    public bool IsNotFound => ResultType == ServiceResultType.NotFound;
    public bool IsForbidden => ResultType == ServiceResultType.Forbidden;
    public bool IsUnauthorized => ResultType == ServiceResultType.Unauthorized;
    public bool IsBadRequest => ResultType == ServiceResultType.BadRequest;

    public static ServiceResult<T> Success(T data) => new() { ResultType = ServiceResultType.Success, Data = data };
    public static ServiceResult<T> NotFound(string message) => new() { ResultType = ServiceResultType.NotFound, ErrorMessage = message };
    public static ServiceResult<T> Forbidden(string? message = null) => new() { ResultType = ServiceResultType.Forbidden, ErrorMessage = message };
    public static ServiceResult<T> Unauthorized(string? message = null) => new() { ResultType = ServiceResultType.Unauthorized, ErrorMessage = message };
    public static ServiceResult<T> BadRequest(string message, object? errorDetails = null) => new() { ResultType = ServiceResultType.BadRequest, ErrorMessage = message, ErrorDetails = errorDetails };
}

public class ServiceResult
{
    public ServiceResultType ResultType { get; set; } = ServiceResultType.Success;
    public string? ErrorMessage { get; set; }
    public object? ErrorDetails { get; set; }

    public bool IsSuccess => ResultType == ServiceResultType.Success;
    public bool IsNotFound => ResultType == ServiceResultType.NotFound;
    public bool IsForbidden => ResultType == ServiceResultType.Forbidden;
    public bool IsUnauthorized => ResultType == ServiceResultType.Unauthorized;
    public bool IsBadRequest => ResultType == ServiceResultType.BadRequest;

    public static ServiceResult Success() => new() { ResultType = ServiceResultType.Success };
    public static ServiceResult NotFound(string message) => new() { ResultType = ServiceResultType.NotFound, ErrorMessage = message };
    public static ServiceResult Forbidden(string? message = null) => new() { ResultType = ServiceResultType.Forbidden, ErrorMessage = message };
    public static ServiceResult Unauthorized(string? message = null) => new() { ResultType = ServiceResultType.Unauthorized, ErrorMessage = message };
    public static ServiceResult BadRequest(string message, object? errorDetails = null) => new() { ResultType = ServiceResultType.BadRequest, ErrorMessage = message, ErrorDetails = errorDetails };
}
