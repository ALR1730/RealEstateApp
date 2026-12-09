using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.Account;
using RealEstateApp.Core.Application.DTOs.Dashboard;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    /// <summary>
    /// Contrato de servicio de cuenta de usuario (Identity).
    /// Implementado en la capa de Infraestructura Persistence.
    /// </summary>
    public interface IAccountService
    {
        Task<AuthenticationResponse> AuthenticateAsync(AuthenticationRequest request);
        Task<AuthenticationResponse> RefreshTokenAsync(string rawRefreshToken);
        Task<bool> RevokeRefreshTokenAsync(string rawRefreshToken, string? userId = null);
        Task<RegisterResponse> RegisterBasicUserAsync(RegisterRequest request);
        Task<RegisterResponse> RegisterUserAsync(RegisterRequest request, string role, string? origin = null, string? route = null);
        Task<string> ConfirmAccountAsync(string userId, string token);
        Task ChangeUserStatusAsync(string userId, bool isActive);
        Task SignOutAsync();
        Task<EditProfileRequest?> GetProfileAsync(string userId);
        Task<EditProfileRequest> UpdateProfileAsync(EditProfileRequest model);
        Task<List<AccountUserDto>> GetUsersInRoleAsync(string roleName);
        Task<AccountUserDto?> GetUserByIdAsync(string id);
        Task<Dictionary<string, AccountUserDto>> GetUsersByIdsAsync(IEnumerable<string> ids);
        Task DeleteUserAsync(string userId);
        Task<string> ForgotPasswordAsync(ForgotPasswordRequest request, string? origin = null);
        Task<string> ResetPasswordAsync(ResetPasswordRequest request);
        Task<ChangePasswordRequest> ChangePasswordAsync(ChangePasswordRequest model);
        Task<UserDashboardMetricsDto> GetUserDashboardMetricsAsync();
    }
}
