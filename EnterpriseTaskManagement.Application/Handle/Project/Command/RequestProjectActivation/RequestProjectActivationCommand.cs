using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.RequestProjectActivation;

public sealed record RequestProjectActivationCommand(Guid ProjectId) : IRequest<Result>;
