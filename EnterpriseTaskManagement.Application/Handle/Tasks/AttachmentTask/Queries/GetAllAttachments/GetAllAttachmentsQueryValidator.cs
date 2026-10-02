using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAllAttachments;

public sealed class GetAllAttachmentsQueryValidator : AbstractValidator<GetAllAttachmentsQuery>
{
    private static readonly string[] SortFields = { "uploadedat", "filename", "filesize" };

    public GetAllAttachmentsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);

        RuleFor(x => x.Keyword).MaximumLength(255);
        RuleFor(x => x.ContentType).MaximumLength(150);

        RuleFor(x => x.SortBy)
            .Must(s => SortFields.Contains(s.ToLowerInvariant()))
            .WithMessage("SortBy không hợp lệ.");

        RuleFor(x => x.UploadedTo)
            .GreaterThanOrEqualTo(x => x.UploadedFrom)
            .When(x => x.UploadedFrom.HasValue && x.UploadedTo.HasValue);
    }
}