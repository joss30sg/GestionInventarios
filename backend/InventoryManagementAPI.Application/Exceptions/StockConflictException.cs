namespace InventoryManagementAPI.Application.Exceptions;

/// <summary>
/// El stock cambió desde que el usuario lo consultó (otro ajuste o movimiento llegó antes).
/// Se responde 409 para que el usuario revise la cantidad actual en vez de sobrescribirla.
/// </summary>
public class StockConflictException : Exception
{
    public int CurrentQuantity { get; }

    public StockConflictException(int currentQuantity)
        : base($"El stock cambió mientras lo editabas: ahora hay {currentQuantity} unidades. Revisa la cantidad y vuelve a intentarlo.")
    {
        CurrentQuantity = currentQuantity;
    }
}
