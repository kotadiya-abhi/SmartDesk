using SmartDesk.Application.DTOs;

namespace SmartDesk.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<Guid> CreateAgentAsync(CreateAgentRequest request);
    Task EnsureAdminAsync(string email, string password);
}
