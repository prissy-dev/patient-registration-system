using PatientRegistration.Models;
using PatientRegistration.Services;

namespace PatientRegistration.Tests;

/// <summary>UNIT / INTEGRATION TESTS for PatientService using an in-memory repository.</summary>
public class PatientServiceTests
{
    private readonly InMemoryPatientRepository _repo = new();
    private readonly PatientService _service;

    public PatientServiceTests()
    {
        _service = new PatientService(_repo, new PatientValidator(TestClock.Now), TestClock.Now);
    }

    // ---------------------------------------------------- Register (FR1, FR2)

    [Fact]
    public void Register_ValidPatient_GetsFirstPatientNumber()
    {
        var result = _service.Register(TestData.ValidPatient());

        Assert.True(result.Success);
        Assert.Equal("PT-2026-0001", result.Patient!.PatientNumber);
        Assert.True(result.Patient.IsActive);
        Assert.Single(_repo.GetAll());
    }

    [Fact]
    public void Register_SecondPatient_GetsNextNumber()
    {
        _service.Register(TestData.ValidPatient());
        var second = _service.Register(TestData.ValidPatient(first: "Tunde", last: "Bello", phone: "08098765432"));

        Assert.Equal("PT-2026-0002", second.Patient!.PatientNumber);
    }

    [Fact]
    public void Register_NumberRestartsEachYear()
    {
        _service.Register(TestData.ValidPatient());

        DateTime nextYear = new(2027, 1, 5);
        var service2027 = new PatientService(_repo, new PatientValidator(() => nextYear), () => nextYear);
        var result = service2027.Register(TestData.ValidPatient(first: "Tunde", last: "Bello", phone: "08098765432"));

        Assert.Equal("PT-2027-0001", result.Patient!.PatientNumber);
    }

    [Fact]
    public void Register_InvalidPhone_IsRejectedAndNotSaved()
    {
        var result = _service.Register(TestData.ValidPatient(phone: "abc123"));

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("exactly 11 digits"));
        Assert.Empty(_repo.GetAll());
    }

    [Fact]
    public void Register_FutureDob_IsRejected()
    {
        var result = _service.Register(TestData.ValidPatient(dob: TestClock.Today.AddYears(1)));

        Assert.False(result.Success);
        Assert.Empty(_repo.GetAll());
    }

    [Fact]
    public void Register_NormalisesGenderAndTrimsSpaces()
    {
        var input = TestData.ValidPatient(first: "  Adaeze ");
        input.Gender = "female";

        var result = _service.Register(input);

        Assert.Equal("Adaeze", result.Patient!.FirstName);
        Assert.Equal("Female", result.Patient.Gender);
    }

    // ------------------------------------------------------ Duplicates (FR10)

    [Fact]
    public void Register_SameNameDobAndPhone_IsRejectedAsDuplicate()
    {
        _service.Register(TestData.ValidPatient());
        var again = _service.Register(TestData.ValidPatient(first: "ADAEZE", last: "okafor"));

        Assert.False(again.Success);
        Assert.Contains(again.Errors, e => e.Contains("already registered"));
        Assert.Single(_repo.GetAll());
    }

    [Fact]
    public void Register_SameNameButDifferentPhone_IsAllowed()
    {
        _service.Register(TestData.ValidPatient());
        var other = _service.Register(TestData.ValidPatient(phone: "08111111111"));

        Assert.True(other.Success);
    }

    // ----------------------------------------------- Retrieve and search (FR3, FR4, FR7)

    [Fact]
    public void GetByNumber_ExistingPatient_ReturnsRecord()
    {
        var number = _service.Register(TestData.ValidPatient()).Patient!.PatientNumber;

        var found = _service.GetByNumber(number);

        Assert.NotNull(found);
        Assert.Equal("Adaeze", found!.FirstName);
    }

    [Fact]
    public void GetByNumber_UnknownNumber_ReturnsNull()
    {
        Assert.Null(_service.GetByNumber("PT-2026-9999"));
    }

    [Theory]
    [InlineData("ada")]          // partial first name
    [InlineData("OKAFOR")]       // last name, different case
    [InlineData("Adaeze Okafor")]// full name
    [InlineData("08012345678")]  // full phone
    [InlineData("0801234")]      // partial phone
    public void Search_FindsPatientByNameOrPhone(string term)
    {
        _service.Register(TestData.ValidPatient());
        _service.Register(TestData.ValidPatient(first: "Tunde", last: "Bello", phone: "09011112222"));

        var results = _service.Search(term);

        Assert.Single(results);
        Assert.Equal("Okafor", results[0].LastName);
    }

    [Fact]
    public void Search_NoMatch_ReturnsEmptyList()
    {
        _service.Register(TestData.ValidPatient());
        Assert.Empty(_service.Search("Zzzz"));
    }

    [Fact]
    public void Search_BlankTerm_ReturnsEmptyList()
    {
        _service.Register(TestData.ValidPatient());
        Assert.Empty(_service.Search("   "));
    }

    [Fact]
    public void GetAll_ReturnsAllActivePatients()
    {
        _service.Register(TestData.ValidPatient());
        _service.Register(TestData.ValidPatient(first: "Tunde", last: "Bello", phone: "09011112222"));

        Assert.Equal(2, _service.GetAll().Count);
    }

    // ------------------------------------------------------------ Update (FR5)

    [Fact]
    public void Update_ChangesDetails_ButNotPatientNumber()
    {
        var registered = _service.Register(TestData.ValidPatient()).Patient!;

        var changes = registered.Clone();
        changes.Phone = "08099999999";
        changes.Address = "5 Marina Road, Lagos";
        changes.PatientNumber = "PT-2026-0001";

        var result = _service.Update(changes);

        Assert.True(result.Success);
        var stored = _service.GetByNumber(registered.PatientNumber)!;
        Assert.Equal("08099999999", stored.Phone);
        Assert.Equal("5 Marina Road, Lagos", stored.Address);
        Assert.Equal(registered.PatientNumber, stored.PatientNumber);
    }

    [Fact]
    public void Update_InvalidData_IsRejectedAndOldDataKept()
    {
        var registered = _service.Register(TestData.ValidPatient()).Patient!;

        var changes = registered.Clone();
        changes.Phone = "123";

        var result = _service.Update(changes);

        Assert.False(result.Success);
        Assert.Equal("08012345678", _service.GetByNumber(registered.PatientNumber)!.Phone);
    }

    [Fact]
    public void Update_UnknownPatient_Fails()
    {
        var ghost = TestData.ValidPatient();
        ghost.PatientNumber = "PT-2026-0042";

        Assert.False(_service.Update(ghost).Success);
    }

    [Fact]
    public void Update_MakingItADuplicateOfAnotherPatient_IsRejected()
    {
        _service.Register(TestData.ValidPatient());
        var second = _service.Register(TestData.ValidPatient(first: "Tunde", last: "Bello", phone: "09011112222")).Patient!;

        var changes = second.Clone();
        changes.FirstName = "Adaeze";
        changes.LastName = "Okafor";
        changes.Phone = "08012345678";
        changes.DateOfBirth = new DateTime(1990, 5, 20);

        Assert.False(_service.Update(changes).Success);
    }

    // ------------------------------------------------------------ Delete (FR6)

    [Fact]
    public void Delete_ByAdministrator_DeactivatesAndHidesRecord()
    {
        var number = _service.Register(TestData.ValidPatient()).Patient!.PatientNumber;

        var result = _service.Delete(number, UserRole.Administrator);

        Assert.True(result.Success);
        Assert.Null(_service.GetByNumber(number));
        Assert.Empty(_service.GetAll());
        Assert.Empty(_service.Search("Okafor"));
        // The record is kept, just inactive.
        Assert.Single(_repo.GetAll());
        Assert.False(_repo.GetAll()[0].IsActive);
    }

    [Fact]
    public void Delete_ByReceptionist_IsRefused()
    {
        var number = _service.Register(TestData.ValidPatient()).Patient!.PatientNumber;

        var result = _service.Delete(number, UserRole.Receptionist);

        Assert.False(result.Success);
        Assert.NotNull(_service.GetByNumber(number));
    }

    [Fact]
    public void Delete_UnknownNumber_Fails()
    {
        Assert.False(_service.Delete("PT-2026-0099", UserRole.Administrator).Success);
    }

    [Fact]
    public void PatientNumber_IsNeverReused_AfterDelete()
    {
        var first = _service.Register(TestData.ValidPatient()).Patient!.PatientNumber;
        _service.Delete(first, UserRole.Administrator);

        var next = _service.Register(TestData.ValidPatient(first: "Tunde", last: "Bello", phone: "09011112222"));

        Assert.Equal("PT-2026-0001", first);
        Assert.Equal("PT-2026-0002", next.Patient!.PatientNumber);
    }

    [Fact]
    public void DuplicateCheck_IgnoresDeletedPatients()
    {
        var number = _service.Register(TestData.ValidPatient()).Patient!.PatientNumber;
        _service.Delete(number, UserRole.Administrator);

        var again = _service.Register(TestData.ValidPatient());

        Assert.True(again.Success);
    }
}
