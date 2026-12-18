using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.Application.Dtos.Security;
using CanvasserCash.Application.Interfaces.Audit;
using CanvasserCash.Application.Interfaces.Campaigns;
using CanvasserCash.Application.Interfaces.Security;
using CanvasserCash.Application.Services;
using CanvasserCash.Application.Validators.Campaigns;
using CanvasserCash.Application.Validators.Security;
using CanvasserCash.Infrastructure.Authorization;
using CanvasserCash.Infrastructure.Context.Core;
using CanvasserCash.Infrastructure.Context;
using CanvasserCash.Infrastructure.Interceptors;
using CanvasserCash.Infrastructure.Security;
using CanvasserCash.core.Configuration;
using CanvasserCash.core.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CanvasserCash.Infrastructure.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Missing connection string 'DefaultConnection' in appsettings.");

        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<AuditSaveChangesInterceptor>();

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            options.UseNpgsql(connectionString)
                   .AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>()));

        services.Configure<PaginationOptions>(configuration.GetSection("Pagination"));
        services.AddScoped(sp => sp.GetRequiredService<IOptions<PaginationOptions>>().Value);

        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddScoped(sp => sp.GetRequiredService<IOptions<JwtOptions>>().Value);

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Seguridad (igual que CheckInvoice)
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IValidator<RoleDto>, RoleValidator>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IValidator<PermissionDto>, PermissionValidator>();
        services.AddScoped<IRolePermissionService, RolePermissionService>();
        services.AddScoped<IAppUserService, AppUserService>();
        services.AddScoped<IValidator<AppUserDto>, AppUserValidator>();
        services.AddScoped<IAppUserRoleService, AppUserRoleService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<IValidator<MenuDto>, MenuValidator>();
        services.AddScoped<IRoleMenuService, RoleMenuService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        // ColporCash
        services.AddScoped<ITeamScopeService, TeamScopeService>();
        services.AddScoped<ICampaignService, CampaignService>();
        services.AddScoped<IValidator<CampaignDto>, CampaignValidator>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IValidator<TeamDto>, TeamValidator>();
        services.AddScoped<ICanvasserService, CanvasserService>();
        services.AddScoped<IValidator<CanvasserDto>, CanvasserValidator>();
        services.AddScoped<IDailyReportService, DailyReportService>();
        services.AddScoped<IValidator<DailyReportDto>, DailyReportValidator>();
        services.AddScoped<IPrizeService, PrizeService>();
        services.AddScoped<IValidator<PrizeDto>, PrizeValidator>();
        services.AddScoped<IRedemptionService, RedemptionService>();
        services.AddScoped<IValidator<RedemptionDto>, RedemptionValidator>();
        services.AddScoped<IAccountService, AccountService>();

        return services;
    }
}
