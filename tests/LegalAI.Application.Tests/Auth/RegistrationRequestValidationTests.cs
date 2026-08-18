using System.ComponentModel.DataAnnotations;
using LegalAI.Application.Auth.DTOs;

namespace LegalAI.Application.Tests.Auth;

public sealed class RegistrationRequestValidationTests
{
    [Fact]
    public void RegisterClientRequest_ValidData_PassesValidation()
    {
        var request = new RegisterClientRequest
        {
            FullName = "Ahmed Mohamed",
            Email = "ahmed@example.com",
            PhoneNumber = "+201000000000",
            Password = "StrongPassword123!",
            ConfirmPassword = "StrongPassword123!"
        };

        var results = Validate(request);

        Assert.Empty(results);
    }

    [Fact]
    public void RegisterClientRequest_MismatchedPasswords_FailsValidation()
    {
        var request = new RegisterClientRequest
        {
            FullName = "Ahmed Mohamed",
            Email = "ahmed@example.com",
            Password = "StrongPassword123!",
            ConfirmPassword = "DifferentPassword123!"
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains("ConfirmPassword"));
    }

    [Fact]
    public void RegisterLawyerRequest_MissingBarRegistrationNumber_FailsValidation()
    {
        var request = new RegisterLawyerRequest
        {
            FullName = "Ahmed Mohamed",
            Email = "lawyer@example.com",
            Password = "StrongPassword123!",
            ConfirmPassword = "StrongPassword123!",
            BarRegistrationNumber = ""
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains("BarRegistrationNumber"));
    }

    [Fact]
    public void LoginRequest_InvalidEmail_FailsValidation()
    {
        var request = new LoginRequest
        {
            Email = "not-an-email",
            Password = "StrongPassword123!"
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains("Email"));
    }

    [Fact]
    public void RefreshTokenRequest_EmptyToken_FailsValidation()
    {
        var request = new RefreshTokenRequest
        {
            RefreshToken = ""
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains("RefreshToken"));
    }

    [Fact]
    public void ForgotPasswordRequest_InvalidEmail_FailsValidation()
    {
        var request = new ForgotPasswordRequest { Email = "invalid-email" };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains("Email"));
    }

    [Fact]
    public void ResetPasswordRequest_MismatchedPasswords_FailsValidation()
    {
        var request = new ResetPasswordRequest
        {
            Email = "user@example.com",
            Token = "opaque-reset-token",
            NewPassword = "NewPassword#123",
            ConfirmPassword = "DifferentPassword#123"
        };

        var results = Validate(request);

        Assert.Contains(results, result => result.MemberNames.Contains("ConfirmPassword"));
    }

    [Fact]
    public void ResetPasswordRequest_ValidData_PassesValidation()
    {
        var request = new ResetPasswordRequest
        {
            Email = "user@example.com",
            Token = "opaque-reset-token",
            NewPassword = "NewPassword#123",
            ConfirmPassword = "NewPassword#123"
        };

        Assert.Empty(Validate(request));
    }

    private static IReadOnlyCollection<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(instance);

        Validator.TryValidateObject(instance, context, results, validateAllProperties: true);

        return results;
    }
}
