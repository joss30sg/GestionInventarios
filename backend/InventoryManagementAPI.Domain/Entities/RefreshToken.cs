namespace InventoryManagementAPI.Domain.Entities;

/// <summary>
/// Token de refresco de sesión. Se entrega al navegador en una cookie httpOnly y en la base
/// solo se guarda su hash: si la base se filtra, los tokens no se pueden reutilizar.
/// Cada uso lo reemplaza por uno nuevo (rotación).
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive(DateTime now) => RevokedAt == null && ExpiresAt > now;
}
