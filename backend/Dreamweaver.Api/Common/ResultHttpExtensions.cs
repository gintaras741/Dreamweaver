using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Dreamweaver.Api.Common;

/// <summary>The only place where service errors are mapped to HTTP status codes.</summary>
public static class ResultHttpExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result, Func<T, IActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value) : controller.ToProblem(result.Error);

    public static IActionResult ToActionResult(this ControllerBase controller, Result result, Func<IActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess() : controller.ToProblem(result.Error);

    public static IActionResult ToProblem(this ControllerBase controller, Error error)
    {
        if (error.Kind == ErrorKind.Validation)
        {
            return controller.ValidationProblemResult(error.FieldErrors ?? new Dictionary<string, string[]>());
        }

        var (status, title) = error.Kind switch
        {
            ErrorKind.NotFound => (StatusCodes.Status404NotFound, "Not found"),
            ErrorKind.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ErrorKind.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorKind.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error"),
        };

        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(controller.HttpContext, status, title, detail: error.Detail);
        if (error.FieldErrors is not null)
        {
            problem.Extensions["errors"] = error.FieldErrors;
        }

        return new ObjectResult(problem) { StatusCode = status };
    }

    /// <summary>422 with a <see cref="ValidationProblemDetails"/> body (<c>errors: { field: [messages] }</c>).</summary>
    public static IActionResult ValidationProblemResult(this ControllerBase controller, IReadOnlyDictionary<string, string[]> errors) =>
        ValidationProblemResult(controller.HttpContext, controller.ProblemDetailsFactory, errors);

    public static ObjectResult ValidationProblemResult(
        HttpContext httpContext,
        Microsoft.AspNetCore.Mvc.Infrastructure.ProblemDetailsFactory factory,
        IReadOnlyDictionary<string, string[]> errors)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in errors)
        {
            foreach (var message in messages)
            {
                modelState.AddModelError(field, message);
            }
        }

        var problem = factory.CreateValidationProblemDetails(
            httpContext,
            modelState,
            StatusCodes.Status422UnprocessableEntity,
            title: "One or more fields are invalid.");

        return new ObjectResult(problem) { StatusCode = StatusCodes.Status422UnprocessableEntity };
    }
}
