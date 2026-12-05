using System.ComponentModel.DataAnnotations;
using AuthServer.Identity.Application.Wrappers;
using MediatR;

namespace AuthServer.Identity.Application.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(request);
        if (Validator.TryValidateObject(request, context, results, validateAllProperties: true))
            return next();

        var messages = results
            .Select(result => result.ErrorMessage)
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .Select(message => message!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var summary = messages.Count > 0 ? string.Join(" ", messages) : "Geçersiz istek parametreleri.";
        if (typeof(TResponse).IsGenericType && typeof(TResponse).GetGenericTypeDefinition() == typeof(ServiceResponse<>))
        {
            var response = Activator.CreateInstance(typeof(TResponse))!;
            typeof(TResponse).GetProperty(nameof(ServiceResponse<object>.Succeeded))!.SetValue(response, false);
            typeof(TResponse).GetProperty(nameof(ServiceResponse<object>.Message))!.SetValue(response, summary);
            typeof(TResponse).GetProperty(nameof(ServiceResponse<object>.Errors))!.SetValue(response, messages);
            return Task.FromResult((TResponse)response);
        }

        throw new ValidationException(summary);
    }
}
