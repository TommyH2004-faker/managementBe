// Infrastructure/Repositories/LoginHistoryRepository.cs
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public class LoginHistoryRepository : ILoginHistoryRepository
{
    private readonly ApplicationDbContext _dbContext;

    public LoginHistoryRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Thêm mới login history
    /// </summary>
    public async Task AddAsync(
        LoginHistory loginHistory, 
        CancellationToken cancellationToken)
    {
        await _dbContext.LoginHistories.AddAsync(loginHistory, cancellationToken);
    }

    /// <summary>
    /// Lấy login history theo Id
    /// </summary>
    public async Task<LoginHistory?> GetByIdAsync(
        Guid id, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.LoginHistories
            .FirstOrDefaultAsync(lh => lh.Id == id, cancellationToken);
    }

    /// <summary>
    /// Lấy tất cả login history của user
    /// </summary>
    public async Task<IEnumerable<LoginHistory>> GetByUserIdAsync(
        Guid userId, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.LoginHistories
            .Where(lh => lh.UserId == userId)
            .OrderByDescending(lh => lh.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lấy login history thành công của user
    /// </summary>
    public async Task<IEnumerable<LoginHistory>> GetSuccessfulLoginsByUserIdAsync(
        Guid userId, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.LoginHistories
            .Where(lh => lh.UserId == userId && lh.IsSuccess)
            .OrderByDescending(lh => lh.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lấy login history thất bại của user
    /// </summary>
    public async Task<IEnumerable<LoginHistory>> GetFailedLoginsByUserIdAsync(
        Guid userId, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.LoginHistories
            .Where(lh => lh.UserId == userId && !lh.IsSuccess)
            .OrderByDescending(lh => lh.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lấy login history trong khoảng thời gian
    /// </summary>
    public async Task<IEnumerable<LoginHistory>> GetByDateRangeAsync(
        Guid userId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken)
    {
        return await _dbContext.LoginHistories
            .Where(lh => lh.UserId == userId 
                && lh.CreatedAt >= startDate 
                && lh.CreatedAt <= endDate)
            .OrderByDescending(lh => lh.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lấy login history theo session
    /// </summary>
    public async Task<IEnumerable<LoginHistory>> GetBySessionIdAsync(
        Guid sessionId, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.LoginHistories
            .Where(lh => lh.SessionId == sessionId)
            .OrderByDescending(lh => lh.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Đếm số lần login thất bại của user trong thời gian gần đây
    /// </summary>
    public async Task<int> CountRecentFailedLoginsAsync(
        Guid userId,
        int minutesBack = 5,
        CancellationToken cancellationToken = default)
    {
        var thresholdTime = DateTime.UtcNow.AddMinutes(-minutesBack);

        return await _dbContext.LoginHistories
            .CountAsync(lh => lh.UserId == userId 
                && !lh.IsSuccess 
                && lh.CreatedAt >= thresholdTime, cancellationToken);
    }

    /// <summary>
    /// Lấy IP addresses đã login của user
    /// </summary>
    public async Task<IEnumerable<string>> GetUniqueIpAddressesByUserIdAsync(
        Guid userId, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.LoginHistories
            .Where(lh => lh.UserId == userId && lh.IsSuccess)
            .Select(lh => lh.IpAddress)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Kiểm tra có bất thường trong login không (login từ IP mới)
    /// </summary>
    public async Task<bool> IsNewIpAddressAsync(
        Guid userId,
        string ipAddress,
        CancellationToken cancellationToken)
    {
        var existingIps = await GetUniqueIpAddressesByUserIdAsync(userId, cancellationToken);
        return !existingIps.Contains(ipAddress);
    }

    /// <summary>
    /// Cập nhật login history
    /// </summary>
    public void Update(LoginHistory loginHistory)
    {
        _dbContext.LoginHistories.Update(loginHistory);
    }

    /// <summary>
    /// Xóa login history
    /// </summary>
    public void Delete(LoginHistory loginHistory)
    {
        _dbContext.LoginHistories.Remove(loginHistory);
    }

    /// <summary>
    /// Xóa login history cũ (hơn N ngày)
    /// </summary>
    public async Task DeleteOldLoginHistoriesAsync(
        int daysOld = 90,
        CancellationToken cancellationToken = default)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-daysOld);

        var oldRecords = await _dbContext.LoginHistories
            .Where(lh => lh.CreatedAt < cutoffDate)
            .ToListAsync(cancellationToken);

        _dbContext.LoginHistories.RemoveRange(oldRecords);
    }

    /// <summary>
    /// Kiểm tra login history có tồn tại
    /// </summary>
    public async Task<bool> ExistsAsync(
        Guid id, 
        CancellationToken cancellationToken)
    {
        return await _dbContext.LoginHistories
            .AnyAsync(lh => lh.Id == id, cancellationToken);
    }
}