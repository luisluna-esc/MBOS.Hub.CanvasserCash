using CanvasserCash.Application.Dtos.Security;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;

namespace CanvasserCash.Application.Interfaces.Security;

public interface IAuthService
{
    Task<ResponseGetObject> Login(LoginDto loginDto, string? ipAddress);
    Task<ResponseGetObject> RefreshToken(RefreshRequestDto refreshRequestDto, string? ipAddress);
    Task<ResponsePost> Logout(LogoutRequestDto logoutRequestDto);
}