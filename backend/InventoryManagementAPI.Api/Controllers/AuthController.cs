using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FluentValidation;
using InventoryManagementAPI.Application.DTOs.Auth;
using InventoryManagementAPI.Application.Interfaces;
using System.Security.Claims;

namespace InventoryManagementAPI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IValidator<UserLoginRequest> _loginValidator;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthService authService,
        IJwtTokenService jwtTokenService,
        IValidator<UserLoginRequest> loginValidator,
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _jwtTokenService = jwtTokenService;
        _loginValidator = loginValidator;
        _logger = logger;
    }

    /// <summary>
    /// Registra un nuevo usuario en el sistema
    /// </summary>
    /// <param name="request">Datos de registro (username, email, password, role)</param>
    /// <returns>JWT Token y datos del usuario registrado</returns>
    /// <response code="200">Registro exitoso. Retorna un token JWT de corta duración y deja el token de refresco en una cookie httpOnly.</response>
    /// <response code="400">Solicitud mal formada o usuario ya existe.</response>
    /// <response code="500">Error interno del servidor.</response>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] UserRegisterRequest request)
    {
        try
        {
            // Validación básica
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new 
                { 
                    success = false,
                    message = "Username y password son requeridos"
                });
            }

            // Registrar usuario
            var result = await _authService.RegisterAsync(request);

            // Verificar si el registro fue exitoso
            if (!result.Success)
            {
                _logger.LogWarning($"Registro fallido: {result.Message}");
                return BadRequest(new 
                { 
                    success = false,
                    message = result.Message
                });
            }

            // Log de auditoría
            _logger.LogInformation($"[AUDIT] Registro exitoso: Usuario={request.Username} | Rol={request.Role ?? "Employee"} | Timestamp={DateTime.UtcNow:O}");
            if (result.User != null)
            {
                SetRefreshCookie(await _authService.IssueRefreshTokenAsync(result.User.Id));
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Excepción en registro: {ex.Message}");
            return StatusCode(500, new 
            { 
                success = false,
                message = "Error al registrar usuario",
                timestamp = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Autentica un usuario y genera JWT Bear Token
    /// </summary>
    /// <param name="request">Credenciales (username, password)</param>
    /// <returns>JWT Token y datos del usuario autenticado</returns>
    /// <response code="200">Autenticación exitosa. Retorna un token JWT de corta duración y deja el token de refresco en una cookie httpOnly.</response>
    /// <response code="400">Solicitud mal formada.</response>
    /// <response code="401">Credenciales inválidas o usuario inactivo.</response>
    /// <response code="500">Error interno del servidor.</response>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] UserLoginRequest request)
    {
        try
        {
            // Validar modelo de entrada
            var validationResult = await _loginValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                _logger.LogWarning($"Validación fallida en login para usuario: {request.Username}");
                return BadRequest(new 
                { 
                    success = false,
                    message = "Datos de login inválidos",
                    errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                });
            }

            // Procesar autenticación
            var result = await _authService.LoginAsync(request);

            // Retornar 401 si las credenciales no son válidas
            if (!result.Success)
            {
                _logger.LogWarning($"[SECURITY] Intento de login fallido para usuario: {request.Username} | Motivo: {result.Message}");
                return Unauthorized(new 
                { 
                    success = false,
                    message = result.Message
                });
            }

            // Log de auditoría para login exitoso
            _logger.LogInformation($"[AUDIT] Login exitoso: Usuario={request.Username} | Rol={result.User?.Role} | IP={HttpContext.Connection.RemoteIpAddress} | Timestamp={DateTime.UtcNow:O}");
            if (result.User != null)
            {
                SetRefreshCookie(await _authService.IssueRefreshTokenAsync(result.User.Id));
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Excepción en login: {ex.Message}");
            return StatusCode(500, new 
            { 
                success = false,
                message = "Error interno del servidor",
                timestamp = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Obtiene el perfil del usuario autenticado
    /// </summary>
    /// <remarks>
    /// Requiere JWT Bearer Token válido en el header Authorization.
    /// El token se valida automáticamente por el middleware [Authorize].
    /// </remarks>
    /// <returns>Datos del usuario autenticado (id, username, email, role)</returns>
    /// <response code="200">Perfil obtenido exitosamente.</response>
    /// <response code="401">Token no válido, expirado o inexistente.</response>
    /// <response code="404">Usuario no encontrado en base de datos.</response>
    /// <response code="500">Error interno del servidor.</response>
    [HttpGet("profile")]
    [Authorize]
    public async Task<ActionResult<UserResponse>> GetProfile()
    {
        try
        {
            // Extraer UserId del JWT token (claim agregado durante login)
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            // Validar que el claim existe y es convertible a int
            if (!int.TryParse(userIdClaim, out int userId))
            {
                _logger.LogWarning("[SECURITY] Intento de acceso con token malformado");
                return Unauthorized(new 
                { 
                    success = false,
                    message = "Token inválido o malformado"
                });
            }

            // Obtener perfil del usuario
            var user = await _authService.GetUserByIdAsync(userId);
            
            // Usuario no encontrado (puede ocurrir si fue eliminado después de login)
            if (user == null)
            {
                _logger.LogWarning($"[SECURITY] Perfil no encontrado para UserId: {userId}");
                return NotFound(new 
                { 
                    success = false,
                    message = "Usuario no encontrado"
                });
            }

            _logger.LogInformation($"[AUDIT] Perfil obtenido: Usuario={user.Username} | Timestamp={DateTime.UtcNow:O}");
            return Ok(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Excepción al obtener perfil: {ex.Message}");
            return StatusCode(500, new 
            { 
                success = false,
                message = "Error interno del servidor",
                timestamp = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Renueva la sesión con el token de refresco de la cookie httpOnly
    /// </summary>
    /// <remarks>
    /// El navegador envía la cookie automáticamente. El token de refresco se rota en cada uso:
    /// el anterior queda revocado y, si se reutiliza, se cierran todas las sesiones del usuario.
    /// </remarks>
    /// <response code="200">Sesión renovada: nuevo token de acceso y datos del usuario.</response>
    /// <response code="401">No hay sesión o expiró.</response>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh()
    {
        var refreshToken = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized(new { success = false, message = "No hay una sesión activa" });
        }

        var result = await _authService.RefreshAsync(refreshToken);
        if (!result.Response.Success || result.RefreshToken == null)
        {
            DeleteRefreshCookie();
            return Unauthorized(new { success = false, message = result.Response.Message });
        }

        SetRefreshCookie(result.RefreshToken);
        return Ok(result.Response);
    }

    /// <summary>
    /// Cierra la sesión: revoca el token de refresco y borra la cookie
    /// </summary>
    /// <response code="200">Sesión cerrada.</response>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var refreshToken = Request.Cookies[RefreshCookieName];
        if (!string.IsNullOrEmpty(refreshToken))
        {
            await _authService.RevokeRefreshTokenAsync(refreshToken);
        }

        DeleteRefreshCookie();
        return Ok(new { success = true, message = "Sesión cerrada" });
    }

    private const string RefreshCookieName = "refresh_token";
    private const string RefreshCookiePath = "/api/auth";

    // httpOnly: el JavaScript de la página no puede leerla (protege ante XSS).
    // SameSite=Strict: el navegador no la envía desde otros sitios (protege ante CSRF).
    private CookieOptions RefreshCookieOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps || !HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(),
        SameSite = SameSiteMode.Strict,
        Path = RefreshCookiePath,
        Expires = expires,
        IsEssential = true
    };

    private void SetRefreshCookie(string token) =>
        Response.Cookies.Append(RefreshCookieName, token, RefreshCookieOptions(DateTimeOffset.UtcNow.AddDays(7)));

    private void DeleteRefreshCookie() =>
        Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions(null));

    /// <summary>
    /// Genera un JWT de demostración para probar la API desde Swagger sin credenciales
    /// </summary>
    /// <remarks>
    /// - En desarrollo entrega un token de Admin.
    /// - En la demo pública (Demo__EnableDemoToken=true) entrega un token de Empleado: sirve para consultar,
    ///   pero crear, editar o ajustar stock sigue exigiendo iniciar sesión como administrador.
    /// - En cualquier otro caso responde 404.
    /// 
    /// Instrucciones:
    /// 1. Ejecuta este endpoint (GET /api/auth/demo-token)
    /// 2. Copia el valor de "token" de la respuesta JSON
    /// 3. Haz clic en el botón "Authorize" (arriba a la derecha)
    /// 4. Pega el token en el campo (sin comillas)
    /// 5. Haz clic en "Authorize"
    /// 6. Ahora puedes probar los endpoints protegidos que permite el rol del token
    /// </remarks>
    /// <returns>JWT Token válido para testing</returns>
    /// <response code="200">Token de demostración generado exitosamente.</response>
    /// <response code="404">El token de demostración no está habilitado en este entorno.</response>
    [HttpGet("demo-token")]
    public IActionResult GetDemoToken(
        [FromServices] IWebHostEnvironment environment,
        [FromServices] IConfiguration configuration)
    {
        var isDevelopment = environment.IsDevelopment();
        if (!isDevelopment && !configuration.GetValue<bool>("Demo:EnableDemoToken"))
        {
            return NotFound();
        }

        try
        {
            // Fuera de desarrollo el token es de Empleado: un visitante puede consultar pero no modificar datos
            var role = isDevelopment ? "Admin" : "Employee";
            var demoToken = _jwtTokenService.GenerateToken(
                userId: isDevelopment ? 1 : 2,
                username: isDevelopment ? "demo_user" : "evaluador",
                role: role
            );
            var minutes = configuration.GetValue("JwtSettings:ExpirationMinutes", 15);

            _logger.LogInformation("[DEMO] Token de demostración generado (rol {Role})", role);

            return Ok(new 
            { 
                success = true,
                token = demoToken,
                role,
                expiresIn = minutes * 60,
                instructions = "Copia el token anterior e introdúcelo en el botón Authorize (arriba a la derecha)",
                message = $"Token de demostración con rol {role}, válido por {minutes} minutos."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error al generar token de demo: {ex.Message}");
            return StatusCode(500, new 
            { 
                success = false,
                message = "Error al generar token de demostración",
                timestamp = DateTime.UtcNow
            });
        }
    }

}
