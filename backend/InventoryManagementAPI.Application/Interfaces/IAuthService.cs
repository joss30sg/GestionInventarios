using InventoryManagementAPI.Application.DTOs.Auth;

namespace InventoryManagementAPI.Application.Interfaces;

public interface IAuthService
{
    /// <summary>
    /// Autentica un usuario y genera JWT Token
    /// </summary>
    Task<AuthResponse> LoginAsync(UserLoginRequest request);
    
    /// <summary>
    /// Registra un nuevo usuario
    /// </summary>
    Task<AuthResponse> RegisterAsync(UserRegisterRequest request);

    /// <summary>
    /// Obtiene información del usuario por ID
    /// </summary>
    Task<UserResponse?> GetUserByIdAsync(int userId);

    /// <summary>
    /// Crea un token de refresco para el usuario y devuelve su valor (solo se guarda el hash)
    /// </summary>
    Task<string> IssueRefreshTokenAsync(int userId);

    /// <summary>
    /// Valida y rota un token de refresco: lo revoca y entrega uno nuevo junto con un token de acceso
    /// </summary>
    Task<RefreshResult> RefreshAsync(string refreshToken);

    /// <summary>
    /// Revoca un token de refresco (cierre de sesión)
    /// </summary>
    Task RevokeRefreshTokenAsync(string refreshToken);
}
