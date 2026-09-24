
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.CreateAttachment;
public sealed class CreateAttachmentHandler
    : IRequestHandler<CreateAttachmentCommand, Result<Guid>>
{
    private readonly ITaskAttachmentRepository _repository;
    private readonly IFileStorageService _fileStorage;
    private readonly IUnitOfWork _unitOfWork;

    public CreateAttachmentHandler(
        ITaskAttachmentRepository repository,
        IFileStorageService fileStorage,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _fileStorage = fileStorage;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateAttachmentCommand request,
        CancellationToken cancellationToken)
    {
        if (request.FileSize <= 0)
            return Result.Failure<Guid>(
                CommonErrors.Validation);

        var uploadResult =
            await _fileStorage.UploadAsync(
                request.FileStream,
                request.OriginalFileName,
                request.ContentType,
                cancellationToken);

        var attachmentResult =
            TaskAttachment.Create(
                request.TaskId,
                uploadResult.FileName,
                request.OriginalFileName,
                uploadResult.FileUrl,
                request.ContentType,
                request.FileSize,
                request.UploadedBy);

        if (attachmentResult.IsFailure)
            return Result.Failure<Guid>(
                attachmentResult.Error);

        var attachment = attachmentResult.Value;

        await _repository.AddAsync(
            attachment,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success(
            attachment.Id);
    }
}