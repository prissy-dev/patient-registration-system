using System.Text.RegularExpressions;
using PatientRegistration.Models;

namespace PatientRegistration.Services;

/// <summary>
/// All validation rules from SRS section 2.5 and NFR7-NFR9 live here.
/// Each XxxError method returns an error message, or null when the value is valid.
/// </summary>
public class PatientValidator
{
    public static readonly string[] AllowedGenders = { "Male", "Female", "Other" };

    public const int MaxNameLength = 50;
    public const int MaxAddressLength = 200;
    public const int PhoneLength = 11;

    // Letters (including accented ones), spaces, hyphens and apostrophes only. Must start with a letter.
    private static readonly Regex NameRegex =
        new(@"^[\p{L}\p{M}][\p{L}\p{M} '\-]*$", RegexOptions.Compiled);

    private static readonly string[] DateFormats = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" };

    private readonly Func<DateTime> _clock;

    /// <param name="clock">Supplies "now". Tests pass a fixed date so results are repeatable.</param>
    public PatientValidator(Func<DateTime>? clock = null)
    {
        _clock = clock ?? (() => DateTime.Now);
    }

    /// <summary>Validates a whole patient and returns every problem found (empty list = valid).</summary>
    public List<string> Validate(Patient patient)
    {
        var errors = new List<string>();

        AddIfNotNull(errors, NameError(patient.FirstName, "First name"));
        AddIfNotNull(errors, NameError(patient.LastName, "Last name"));
        AddIfNotNull(errors, DobError(patient.DateOfBirth));
        AddIfNotNull(errors, GenderError(patient.Gender));
        AddIfNotNull(errors, PhoneError(patient.Phone));
        AddIfNotNull(errors, AddressError(patient.Address));
        AddIfNotNull(errors, NextOfKinError(patient.NextOfKin));

        return errors;
    }

    // ---------- Boolean checks (match the class diagram) ----------

    public bool IsValidName(string? name) => NameError(name, "Name") == null;

    public bool IsValidPhone(string? phone) => PhoneError(phone) == null;

    public bool IsValidDob(DateTime dob) => DobError(dob) == null;

    // ---------- Field checks that return a message ----------

    public string? NameError(string? value, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
            return $"{label} is required.";
        if (value.Trim().Length > MaxNameLength)
            return $"{label} must not be longer than {MaxNameLength} characters.";
        if (!NameRegex.IsMatch(value.Trim()))
            return $"{label} may contain only letters, spaces, hyphens and apostrophes.";
        return null;
    }

    public string? PhoneError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Phone number is required.";

        string phone = value.Trim();
        if (phone.Length != PhoneLength || !phone.All(char.IsAsciiDigit))
            return "Phone number must be exactly 11 digits (digits only, no spaces or symbols).";
        return null;
    }

    public string? DobError(DateTime dob)
    {
        if (dob == default)
            return "Date of birth is required.";
        if (dob.Date > _clock().Date)
            return "Date of birth cannot be in the future.";
        if (dob.Year < 1900)
            return "Date of birth is not a valid date (year must be 1900 or later).";
        return null;
    }

    public string? GenderError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Gender is required (Male, Female or Other).";
        if (!AllowedGenders.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase))
            return "Gender must be one of: Male, Female, Other.";
        return null;
    }

    public string? AddressError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Address is required.";
        if (value.Trim().Length > MaxAddressLength)
            return $"Address must not be longer than {MaxAddressLength} characters.";
        return null;
    }

    public string? NextOfKinError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Next of kin is required.";
        return null;
    }

    /// <summary>
    /// Used by the UI: turns typed text such as 25/12/1990 or 1990-12-25 into a date and
    /// returns an error message when it cannot be understood or is not an acceptable birth date.
    /// </summary>
    public string? DobTextError(string? text, out DateTime dob)
    {
        dob = default;

        if (string.IsNullOrWhiteSpace(text))
            return "Date of birth is required.";

        if (!DateTime.TryParseExact(text.Trim(), DateFormats,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out dob))
        {
            dob = default;
            return "Date of birth must be a real date in the format dd/MM/yyyy (e.g. 25/12/1990).";
        }

        return DobError(dob);
    }

    private static void AddIfNotNull(List<string> errors, string? error)
    {
        if (error != null) errors.Add(error);
    }
}
