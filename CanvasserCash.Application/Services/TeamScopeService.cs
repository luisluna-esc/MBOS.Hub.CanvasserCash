using CanvasserCash.Application.Interfaces.Campaigns;
using CanvasserCash.Application.Interfaces.Security;
using CanvasserCash.core.Entities.Campaigns;
using CanvasserCash.core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CanvasserCash.Application.Services;

public class TeamScopeService : ITeamScopeService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private HashSet<long>? _cached;
    private bool _loaded;

    public TeamScopeService(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public bool IsAdmin => _currentUser.IsInRole(AppRoles.Superuser) || _currentUser.IsInRole(AppRoles.Administrator);

    public async Task<HashSet<long>?> GetAllowedTeamIdsAsync()
    {
        if (IsAdmin)
        {
            return null;
        }

        if (!_loaded)
        {
            var userId = _currentUser.AppUserId ?? 0;
            _cached = (await _unitOfWork.Repository<TeamLeader>().Query()
                .Where(l => l.AppUserId == userId)
                .Select(l => l.TeamId)
                .ToListAsync()).ToHashSet();
            _loaded = true;
        }

        return _cached;
    }

    public async Task<bool> CanUseTeamAsync(long teamId)
    {
        var allowed = await GetAllowedTeamIdsAsync();
        return allowed is null || allowed.Contains(teamId);
    }
}
