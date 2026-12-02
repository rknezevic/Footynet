using FluentValidation;
using Footynet.DTOs;
using Footynet.Localization;
using Footynet.Models;

namespace Footynet.Validators;

public class CreateReportDtoValidator : AbstractValidator<CreateReportDto>
{
    public CreateReportDtoValidator()
    {
        RuleFor(x => x.ReportedUserId)
            .NotEqual(Guid.Empty).WithMessage(AppMessages.Validation.ReportUserRequired);

        RuleFor(x => x.Reason)
            .IsInEnum().WithMessage(AppMessages.Validation.ReportReasonInvalid);

        RuleFor(x => x.Details)
            .NotEmpty().WithMessage(AppMessages.Validation.ReportDetailsRequired)
            .When(x => x.Reason == ReportReason.Other);

        RuleFor(x => x.Details)
            .MaximumLength(1000).WithMessage(AppMessages.Validation.ReportDetailsTooLong);
    }
}
