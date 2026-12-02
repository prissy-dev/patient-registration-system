using PatientRegistration.Services;

namespace PatientRegistration.Tests;

/// <summary>UNIT TESTS for PatientValidator (SRS section 2.5, NFR7-NFR9).</summary>
public class PatientValidatorTests
{
    private readonly PatientValidator _validator = new(TestClock.Now);

    [Fact]
    public void Validate_ValidPatient_ReturnsNoErrors()
    {
        var errors = _validator.Validate(TestData.ValidPatient());
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("Ade")]
    [InlineData("Mary-Jane")]
    [InlineData("O'Neil")]
    [InlineData("Chukwuemeka Obi")]
    [InlineData("Ọlábísí")]
    public void IsValidName_AcceptsLettersSpacesHyphensApostrophes(string name)
    {
        Assert.True(_validator.IsValidName(name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("J0hn")]
    [InlineData("Jo@n")]
    [InlineData("-John")]
    public void IsValidName_RejectsEmptyOrIllegalCharacters(string name)
    {
        Assert.False(_validator.IsValidName(name));
    }

    [Fact]
    public void NameError_TooLong_IsRejected()
    {
        Assert.NotNull(_validator.NameError(new string('a', 51), "First name"));
    }

    [Theory]
    [InlineData("08012345678")]
    [InlineData("07098765432")]
    public void IsValidPhone_AcceptsExactly11Digits(string phone)
    {
        Assert.True(_validator.IsValidPhone(phone));
    }

    [Theory]
    [InlineData("abc123")]
    [InlineData("0801234567")]      // 10 digits
    [InlineData("080123456789")]    // 12 digits
    [InlineData("0801234567a")]
    [InlineData("0801 234 5678")]
    [InlineData("")]
    public void IsValidPhone_RejectsAnythingElse(string phone)
    {
        Assert.False(_validator.IsValidPhone(phone));
    }

    [Fact]
    public void PhoneError_Abc123_GivesTheScenario3Message()
    {
        string? error = _validator.PhoneError("abc123");
        Assert.NotNull(error);
        Assert.Contains("exactly 11 digits", error);
    }

    [Fact]
    public void IsValidDob_FutureDate_IsRejected()
    {
        Assert.False(_validator.IsValidDob(TestClock.Today.AddDays(1)));
    }

    [Fact]
    public void IsValidDob_Today_IsAccepted()
    {
        Assert.True(_validator.IsValidDob(TestClock.Today));
    }

    [Fact]
    public void IsValidDob_Default_IsRejected()
    {
        Assert.False(_validator.IsValidDob(default));
    }

    [Theory]
    [InlineData("25/12/1990")]
    [InlineData("1990-12-25")]
    public void DobTextError_AcceptsSupportedFormats(string text)
    {
        Assert.Null(_validator.DobTextError(text, out DateTime dob));
        Assert.Equal(new DateTime(1990, 12, 25), dob);
    }

    [Theory]
    [InlineData("not a date")]
    [InlineData("31/02/1990")]
    [InlineData("")]
    public void DobTextError_RejectsInvalidText(string text)
    {
        Assert.NotNull(_validator.DobTextError(text, out _));
    }

    [Theory]
    [InlineData("Male")]
    [InlineData("female")]
    [InlineData("OTHER")]
    public void GenderError_AcceptsAllowedValues(string gender)
    {
        Assert.Null(_validator.GenderError(gender));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Robot")]
    public void GenderError_RejectsOtherValues(string gender)
    {
        Assert.NotNull(_validator.GenderError(gender));
    }

    [Fact]
    public void AddressError_Over200Characters_IsRejected()
    {
        Assert.NotNull(_validator.AddressError(new string('x', 201)));
        Assert.Null(_validator.AddressError(new string('x', 200)));
    }

    [Fact]
    public void Validate_EmptyPatient_ReportsEveryMissingField()
    {
        var errors = _validator.Validate(new Models.Patient());
        Assert.True(errors.Count >= 6);
    }
}
