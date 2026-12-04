namespace Api.Contracts.Validation;

public interface IValidator<in T>
{
    ValidationResult Validate(T instance);
}

public sealed class ValidationResult
{
    public bool IsValid => Errors.Count == 0;

    public List<string> Errors { get; } = [];
}
