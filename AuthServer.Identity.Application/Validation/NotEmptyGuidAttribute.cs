using System.ComponentModel.DataAnnotations;

namespace AuthServer.Identity.Application.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class NotEmptyGuidAttribute : ValidationAttribute
{
    public NotEmptyGuidAttribute()
        : base("Geçerli bir kimlik değeri girilmelidir.")
    {
    }

    public override bool IsValid(object? value) => value switch
    {
        null => true,
        Guid guid => guid != Guid.Empty,
        _ => false
    };
}
