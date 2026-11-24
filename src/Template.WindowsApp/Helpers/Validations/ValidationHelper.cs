namespace Template.WindowsApp.Helpers.Validations;

using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using Smart.Mvvm.Resolver;

internal static class ValidationHelper
{
    [ThreadStatic]
    private static List<ValidationResult>? validationResults;

    public static void Validate(object target, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type, string name, ErrorInfo errors)
    {
        validationResults ??= [];

        if (!TryValidate(target, type, name, validationResults))
        {
            errors.AddError(name, validationResults[0].ErrorMessage!);
        }

        validationResults.Clear();
    }

    public static bool IsValid(object target, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type, string name) =>
        TryValidate(target, type, name, null);

    private static bool TryValidate(object target, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type, string name, List<ValidationResult>? results)
    {
        var accessor = AccessorProvider.FindAccessor(type) ?? throw new InvalidOperationException($"Accessor is not supported. type=[{type}]");
        var value = accessor.GetValue(target, name);
        var property = type.GetProperty(name);
        var context = new ValidationContext(target, property?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? name, ResolveProvider.Default, null)
        {
            MemberName = name
        };
        return Validator.TryValidateValue(value, context, results, property?.GetCustomAttributes<ValidationAttribute>() ?? []);
    }
}
