
namespace EnterpriseTaskManagement.Application.Repositories;

using EnterpriseTaskManagement.Domain.Entities.Identity;

public interface IRefreshTokenRepository
{
    Task AddAsync(
        RefreshToken refreshToken,
        CancellationToken cancellationToken = default);

    Task<RefreshToken?> GetByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default);

    void Update(RefreshToken refreshToken);
}
