using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using TicketService.Api.Contracts;

namespace TicketService.Api;

/// <summary>Logs requests that could not be parsed, which never reach the service.</summary>
public static class InvalidRequestLogging
{
    private static readonly string[] KnownFields =
        typeof(TicketEventRequest).GetProperties().Select(p => p.Name).ToArray();

    public static void LogInvalidRequests(this ApiBehaviorOptions options)
    {
        var createResponse = options.InvalidModelStateResponseFactory;

        options.InvalidModelStateResponseFactory = context =>
        {
            var fields = context.ModelState
                .Where(entry => entry.Value?.ValidationState == ModelValidationState.Invalid)
                .Select(entry => FieldName(entry.Key))
                .Distinct()
                .ToList();

            // ASP.NET also marks the whole request as invalid. That says nothing when a field is named.
            if (fields.Count > 1) fields.Remove("body");

            // Field names only: values and error messages may contain customer data.
            context.HttpContext.RequestServices.GetRequiredService<ILogger<TicketEventRequest>>()
                .LogWarning("Unparseable request, bad fields: {Fields}", string.Join(", ", fields));

            return createResponse(context);
        };
    }

    // Model state keys look like "$.status". Anything that is not a known field is reported as "body",
    // so that text sent by the caller never reaches the log.
    private static string FieldName(string key)
    {
        var name = KnownFields.FirstOrDefault(
            field => string.Equals(key.Replace("$.", ""), field, StringComparison.OrdinalIgnoreCase));

        return name is null ? "body" : char.ToLowerInvariant(name[0]) + name[1..];
    }
}
