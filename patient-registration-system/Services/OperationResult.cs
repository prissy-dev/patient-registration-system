using PatientRegistration.Models;

namespace PatientRegistration.Services;

/// <summary>
/// Returned by the service so the UI can show every error at once
/// instead of the service throwing exceptions for normal bad input.
/// </summary>
public class OperationResult
{
    public List<string> Errors { get; } = new();

    public bool Success => Errors.Count == 0;

    /// <summary>The patient that was created or changed (only set on success).</summary>
    public Patient? Patient { get; private set; }

    public static OperationResult Ok(Patient? patient = null) => new() { Patient = patient };

    public static OperationResult Fail(string error)
    {
        var result = new OperationResult();
        result.Errors.Add(error);
        return result;
    }

    public static OperationResult Fail(IEnumerable<string> errors)
    {
        var result = new OperationResult();
        result.Errors.AddRange(errors);
        return result;
    }
}
