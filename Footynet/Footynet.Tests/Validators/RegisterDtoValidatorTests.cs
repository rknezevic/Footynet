using FluentValidation.TestHelper;
using Footynet.DTOs;
using Footynet.Models;
using Footynet.Validators;

namespace Footynet.Tests.Validators;

public class RegisterDtoValidatorTests
{
    private readonly RegisterDtoValidator _validator = new();

    private static DateOnly YearsAgo(int years, int extraDays = 0) =>
        DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-years).AddDays(extraDays);

    private static RegisterDto ValidPlayer() => new()
    {
        Email = "igrac@example.com",
        Password = "Lozinka123",
        ConfirmPassword = "Lozinka123",
        Role = RoleType.Player,
        AcceptTerms = true,
        FirstName = "Ivan",
        LastName = "Horvat",
        DateOfBirth = YearsAgo(22),
        City = "Split"
    };

    private static RegisterDto ValidClub() => new()
    {
        Email = "klub@example.com",
        Password = "Lozinka123",
        ConfirmPassword = "Lozinka123",
        Role = RoleType.Club,
        AcceptTerms = true,
        Name = "NK Primjer",
        LeagueId = Guid.NewGuid(),
        Documents = [new RegisterDocumentDto { FileName = "ovlastenje.pdf", Data = Pdf }]
    };

    private static readonly byte[] Pdf = "%PDF-1.7\n1 0 obj\n"u8.ToArray();

    [Fact]
    public void Club_WithoutDocuments_Fails()
    {
        var dto = ValidClub();
        dto.Documents = [];
        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Documents);
        dto.Documents = null;
        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Documents);
    }

    [Fact]
    public void Club_WithTooManyDocuments_Fails()
    {
        var dto = ValidClub();
        dto.Documents = Enumerable.Range(0, 4).Select(i => new RegisterDocumentDto { FileName = $"{i}.pdf", Data = Pdf }).ToList();
        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Documents);
    }

    [Fact]
    public void Club_DocumentThatIsNotPdfOrImage_Fails()
    {
        var dto = ValidClub();
        // An HTML page renamed to .pdf: the name doesn't matter, the bytes do
        dto.Documents = [new RegisterDocumentDto { FileName = "ovlastenje.pdf", Data = "<html><script>alert(1)</script>"u8.ToArray() }];
        _validator.TestValidate(dto).ShouldHaveAnyValidationError();
    }

    [Fact]
    public void Club_DocumentOverSizeLimit_Fails()
    {
        var dto = ValidClub();
        var big = new byte[ClubDocumentRules.MaxBytes + 1];
        Pdf.CopyTo(big, 0);
        dto.Documents = [new RegisterDocumentDto { FileName = "velik.pdf", Data = big }];
        _validator.TestValidate(dto).ShouldHaveAnyValidationError();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("HR")]
    [InlineData("ba")]
    [InlineData("XK")]
    public void Player_Nationality_KnownOrMissing_Passes(string? code)
    {
        var dto = ValidPlayer();
        dto.Nationality = code;
        _validator.TestValidate(dto).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("XX")]
    [InlineData("HRV")]
    [InlineData("Hrvatska")]
    public void Player_Nationality_Unknown_Fails(string code)
    {
        var dto = ValidPlayer();
        dto.Nationality = code;
        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Nationality);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://semafor.hns.family/igraci/12345/ivan-horvat/")]
    public void Player_HnsLink_EmptyOrSemafor_Passes(string? url)
    {
        var dto = ValidPlayer();
        dto.HnsProfileUrl = url;
        _validator.TestValidate(dto).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("http://semafor.hns.family/igraci/12345/")]        // not https
    [InlineData("https://semafor.hns.family.evil.com/igraci/1/")]  // other site
    [InlineData("https://evil.com/?semafor.hns.family")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://semafor.hns.family/")]                    // home page, not a profile
    [InlineData("nije link")]
    public void Player_HnsLink_Other_Fails(string url)
    {
        var dto = ValidPlayer();
        dto.HnsProfileUrl = url;
        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.HnsProfileUrl);
    }

    [Fact]
    public void ValidPlayer_PassesValidation()
    {
        _validator.TestValidate(ValidPlayer()).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ValidClub_PassesValidation()
    {
        _validator.TestValidate(ValidClub()).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("nije-email")]
    public void InvalidEmail_Fails(string email)
    {
        var dto = ValidPlayer();
        dto.Email = email;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("Kratka1")]      // too short
    [InlineData("lozinka123")]   // no uppercase letter
    [InlineData("LozinkaBez")]   // no digit
    public void WeakPassword_Fails(string password)
    {
        var dto = ValidPlayer();
        dto.Password = password;
        dto.ConfirmPassword = password;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void TermsNotAccepted_Fails()
    {
        var dto = ValidClub();
        dto.AcceptTerms = false;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.AcceptTerms);
    }

    [Theory]
    [InlineData("Lozinka123", "Lozinka123", true)]
    [InlineData("lozinka123", "lozinka123", false)]   // same password rules as registration
    [InlineData("Lozinka123", "Lozinka124", false)]   // confirmation must match
    public void ResetPassword_UsesRegistrationRules(string password, string confirm, bool valid)
    {
        var result = new ResetPasswordDtoValidator().TestValidate(new ResetPasswordDto { Token = "t", Password = password, ConfirmPassword = confirm });

        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public void MismatchedConfirmation_Fails()
    {
        var dto = ValidPlayer();
        dto.ConfirmPassword = "Lozinka124";

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.ConfirmPassword);
    }

    [Theory]
    [InlineData(15, 0)]
    [InlineData(16, 1)]     // turns 16 tomorrow: still 15
    [InlineData(51, 0)]
    public void PlayerAgeOutOfRange_Fails(int years, int extraDays)
    {
        var dto = ValidPlayer();
        dto.DateOfBirth = YearsAgo(years, extraDays);

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.DateOfBirth);
    }

    [Fact]
    public void PlayerTurningSixteenToday_Passes()
    {
        var dto = ValidPlayer();
        dto.DateOfBirth = YearsAgo(16);

        _validator.TestValidate(dto).ShouldNotHaveValidationErrorFor(x => x.DateOfBirth);
    }

    [Fact]
    public void PlayerWithoutDateOfBirth_Fails()
    {
        var dto = ValidPlayer();
        dto.DateOfBirth = null;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.DateOfBirth);
    }

    [Fact]
    public void ClubWithoutLeague_Fails()
    {
        var dto = ValidClub();
        dto.LeagueId = null;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.LeagueId);
    }

    [Fact]
    public void ClubDoesNotNeedPlayerFields()
    {
        var result = _validator.TestValidate(ValidClub());

        result.ShouldNotHaveValidationErrorFor(x => x.FirstName);
        result.ShouldNotHaveValidationErrorFor(x => x.DateOfBirth);
    }
}
