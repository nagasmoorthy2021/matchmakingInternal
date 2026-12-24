using FluentValidation;

namespace MatchMaking.Api;

public sealed class RegisterValidator : AbstractValidator<RegisterRequest>
{
    public RegisterValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).MinimumLength(8).MaximumLength(128);
    }
}

public sealed class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class CreateProfileValidator : AbstractValidator<CreateProfileRequest>
{
    public CreateProfileValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Interests).NotNull().Must(v => v.Length is >= 1 and <= 20);
        RuleFor(x => x.Visibility).Must(v => Enum.TryParse<ProfileVisibility>(v, true, out _));
    }
}

public sealed class UpdateProfileValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Interests).NotNull().Must(v => v.Length is >= 1 and <= 20);
        RuleFor(x => x.Visibility).Must(v => Enum.TryParse<ProfileVisibility>(v, true, out _));
    }
}

public sealed class ReviewProfileValidator : AbstractValidator<ReviewProfileRequest>
{
    public ReviewProfileValidator()
    {
        RuleFor(x => x.Decision).Must(v => v is "approve" or "reject" or "blacklist");
    }
}

public sealed class ProfileSearchRequestValidator : AbstractValidator<ProfileSearchRequest>
{
    public ProfileSearchRequestValidator()
    {
        RuleFor(x => x.Text).NotEmpty().MaximumLength(500);
    }
}
