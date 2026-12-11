using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Functions.Validation;

/// <summary>
/// Small helper that runs DataAnnotations validation on a DTO.
///
/// Azure Functions has no automatic model binding pipeline like MVC
/// controllers do, so validation has to be invoked explicitly.
/// </summary>
public static class ModelValidator
{
    /// <summary>
    /// Validates <paramref name="model"/> against its DataAnnotations
    /// attributes.
    /// </summary>
    /// <returns>True when the model is valid; otherwise false, with
    /// <paramref name="errors"/> populated.</returns>
    public static bool TryValidate(object model, out List<string> errors)
    {
        var context = new ValidationContext(model, serviceProvider: null, items: null);
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(model, context, results, validateAllProperties: true);

        errors = results
            .Select(r => r.ErrorMessage ?? "Invalid value supplied.")
            .ToList();

        return isValid;
    }
}
