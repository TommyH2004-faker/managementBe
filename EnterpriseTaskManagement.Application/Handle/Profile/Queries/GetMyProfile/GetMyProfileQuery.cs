using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Profile.Queries.GetMyProfile;
public sealed record GetMyProfileQuery
    : IRequest<Result<MyProfileResponse>>;