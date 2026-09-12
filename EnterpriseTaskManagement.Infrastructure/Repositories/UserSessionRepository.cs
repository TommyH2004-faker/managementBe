// Infrastructure/Repositories/UserSessionRepository.cs
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public class UserSessionRepository : IUserSessionRepository
{
    private readonly ApplicationDbContext _dbContext;

    public UserSessionRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Lấy tất cả sessions đang hoạt động của user (chưa revoke và chưa expired)
    /// </summary>
    public async Task<IEnumerable<UserSession>> GetAllActiveSessionsByUserIdAsync(
        Guid userId, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .Where(s => s.UserId == userId 
                && !s.IsRevoked 
                && s.ExpiredAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lấy session theo Id
    /// </summary>
    public async Task<UserSession?> GetByIdAsync(
        Guid id, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    /// <summary>
    /// Lấy tất cả sessions của user (bao gồm cả revoked và expired)
    /// </summary>
    public async Task<IEnumerable<UserSession>> GetByUserIdAsync(
        Guid userId, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lấy session theo SessionToken
    /// </summary>
    public async Task<UserSession?> GetBySessionTokenAsync(
        Guid sessionToken, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .FirstOrDefaultAsync(s => s.SessionToken == sessionToken, cancellationToken);
    }

    /// <summary>
    /// Lấy session active theo SessionToken
    /// </summary>
    public async Task<UserSession?> GetActiveBySessionTokenAsync(
        Guid sessionToken, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .FirstOrDefaultAsync(s => s.SessionToken == sessionToken 
                && !s.IsRevoked 
                && s.ExpiredAt > DateTime.UtcNow, cancellationToken);
    }

    /// <summary>
    /// Thêm mới session
    /// </summary>
    public async Task AddAsync(
        UserSession session, 
        CancellationToken cancellationToken)
    {
        await _dbContext.UserSessions.AddAsync(session, cancellationToken);
    }

    /// <summary>
    /// Cập nhật session
    /// </summary>
    public void Update(UserSession session)
    {
        _dbContext.UserSessions.Update(session);
    }

    /// <summary>
    /// Xóa session
    /// </summary>
    public void Delete(UserSession session)
    {
        _dbContext.UserSessions.Remove(session);
    }

    /// <summary>
    /// Kiểm tra session có tồn tại
    /// </summary>
    public async Task<bool> ExistsAsync(
        Guid id, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .AnyAsync(s => s.Id == id, cancellationToken);
    }

    /// <summary>
    /// Lấy session cũ nhất của user để xóa khi vượt quá maxSessions
    /// </summary>
    public async Task<UserSession?> GetOldestActiveSessionByUserIdAsync(
        Guid userId, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .Where(s => s.UserId == userId 
                && !s.IsRevoked 
                && s.ExpiredAt > DateTime.UtcNow)
            .OrderBy(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Đếm số active sessions của user
    /// </summary>
    public async Task<int> CountActiveSessionsByUserIdAsync(
        Guid userId, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSessions
            .CountAsync(s => s.UserId == userId 
                && !s.IsRevoked 
                && s.ExpiredAt > DateTime.UtcNow, cancellationToken);
    }
}