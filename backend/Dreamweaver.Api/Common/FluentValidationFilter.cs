using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Dreamweaver.Api.Common;

/// <summary>
/// Runs the FluentValidation validator for every action argument that has one.
/// Failures return 422 with a ValidationProblemDetails body.
/// </summary>
/// <remarks>
/// Model binding runs before this filter. If binding failed (bad JSON, wrong types), the
/// [ApiController] filter has already returned 400 and this code never runs.
/// </remarks>
public sealed class FluentValidationFilter(ProblemDetailsFactory problemDetailsFactory) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new Dictionary<string, List<string>>();

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator)
            {
                continue;
            }

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
            foreach (var failure in result.Errors)
            {
                if (!errors.TryGetValue(failure.PropertyName, out var messages))
                {
                    errors[failure.PropertyName] = messages = [];
                }

                messages.Add(failure.ErrorMessage);
            }
        }

        if (errors.Count > 0)
        {
            context.Result = ResultHttpExtensions.ValidationProblemResult(
                context.HttpContext,
                problemDetailsFactory,
                errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
            return;
        }

        await next();
    }
}

public static class ModelBindingErrors
{
    /// <summary>
    /// Anything left in ModelState comes from model binding or JSON parsing (all validation
    /// runs through FluentValidation), so it means the request itself is malformed: 400.
    /// </summary>
    public static IActionResult BadRequest(ActionContext context)
    {
        var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateValidationProblemDetails(
            context.HttpContext,
            context.ModelState,
            StatusCodes.Status400BadRequest,
            title: "The request is malformed.",
            detail: "The body or query string could not be read. Check the JSON syntax and value types.");

        return new BadRequestObjectResult(problem);
    }
}
