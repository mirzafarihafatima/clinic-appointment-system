using Clinic.Application.Common;

namespace Clinic.Web.Endpoints;

internal static class ResultExtensions
{
    /// <summary>Turns a use-case result into the right HTTP response.</summary>
    public static IResult ToHttp<T>(this Result<T> result, Func<T, IResult>? onSuccess = null) =>
        result.IsSuccess
            ? (onSuccess?.Invoke(result.Value) ?? Results.Ok(result.Value))
            : result.Error!.ToProblem();

    public static IResult ToHttp(this Result result) =>
        result.IsSuccess ? Results.NoContent() : result.Error!.ToProblem();

    private static IResult ToProblem(this Error error) => error.Type switch
    {
        ErrorType.NotFound => Results.Problem(error.Message, statusCode: StatusCodes.Status404NotFound, title: "Not found"),
        ErrorType.Conflict => Results.Problem(error.Message, statusCode: StatusCodes.Status409Conflict, title: "Conflict"),
        _ => Results.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: "Validation failed")
    };
}
