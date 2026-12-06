import { useEffect, useState } from 'react';
import { inventoryApi } from '../services/api';
import './MovementHistoryModal.css';

export interface StockMovement {
  id: number;
  movementType: string;
  quantity: number;
  balanceBefore: number;
  balanceAfter: number;
  notes: string;
  adjustmentReason?: string | null;
  createdAt: string;
  createdBy: string;
}

interface MovementHistoryModalProps {
  productId: number;
  productName: string;
  onClose: () => void;
}

const PAGE_SIZE = 10;

const TYPE_LABELS: Record<string, string> = {
  Purchase: 'Compra',
  Sale: 'Venta',
  Adjustment: 'Ajuste',
  Return: 'Devolución',
  Damage: 'Merma',
  Transfer: 'Transferencia',
};

const dateFormatter = new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium', timeStyle: 'short' });

// La API devuelve fechas UTC sin zona; se marcan como UTC para mostrarlas en la hora local
function formatDate(value: string) {
  const date = new Date(/[zZ]|[+-]\d\d:\d\d$/.test(value) ? value : `${value}Z`);
  return dateFormatter.format(date);
}

export function MovementHistoryModal({ productId, productName, onClose }: MovementHistoryModalProps) {
  const [movements, setMovements] = useState<StockMovement[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    const load = async () => {
      setLoading(true);
      setError('');
      try {
        const response = await inventoryApi.getMovements({ productId, page, pageSize: PAGE_SIZE });
        if (!active) return;
        const result = response.data?.data;
        setMovements(result?.data ?? []);
        setTotalPages(Math.max(result?.pagination?.totalPages ?? 1, 1));
      } catch {
        if (active) setError('No se pudo cargar el historial de movimientos.');
      } finally {
        if (active) setLoading(false);
      }
    };
    load();
    return () => {
      active = false;
    };
  }, [productId, page]);

  return (
    <div className="history-overlay" onClick={onClose}>
      <div
        className="history-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="history-title"
        onClick={e => e.stopPropagation()}
      >
        <div className="history-header">
          <div>
            <h3 id="history-title">Historial de movimientos</h3>
            <p className="history-product">{productName}</p>
          </div>
          <button type="button" className="history-close" aria-label="Cerrar" onClick={onClose}>×</button>
        </div>

        {error && <div className="history-error" role="alert">{error}</div>}

        {loading ? (
          <p className="history-empty">Cargando movimientos...</p>
        ) : movements.length === 0 && !error ? (
          <p className="history-empty">Este producto aún no tiene movimientos.</p>
        ) : (
          <div className="history-table-wrapper">
            <table className="history-table">
              <thead>
                <tr>
                  <th>Fecha</th>
                  <th>Tipo</th>
                  <th>Cantidad</th>
                  <th>Saldo</th>
                  <th>Detalle</th>
                  <th>Usuario</th>
                </tr>
              </thead>
              <tbody>
                {movements.map(m => {
                  const change = m.balanceAfter - m.balanceBefore;
                  return (
                    <tr key={m.id}>
                      <td>{formatDate(m.createdAt)}</td>
                      <td><span className={`history-type type-${m.movementType.toLowerCase()}`}>{TYPE_LABELS[m.movementType] ?? m.movementType}</span></td>
                      <td className={change > 0 ? 'qty-up' : change < 0 ? 'qty-down' : ''}>
                        {change > 0 ? `+${change}` : change}
                      </td>
                      <td>{m.balanceBefore} → {m.balanceAfter}</td>
                      <td className="history-detail">
                        {m.adjustmentReason && <strong>{m.adjustmentReason}</strong>}
                        {m.adjustmentReason && m.notes && ' · '}
                        {m.notes}
                      </td>
                      <td>{m.createdBy}</td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}

        {totalPages > 1 && (
          <div className="history-pagination">
            <button type="button" onClick={() => setPage(p => p - 1)} disabled={page <= 1 || loading}>← Anterior</button>
            <span>Página {page} de {totalPages}</span>
            <button type="button" onClick={() => setPage(p => p + 1)} disabled={page >= totalPages || loading}>Siguiente →</button>
          </div>
        )}
      </div>
    </div>
  );
}
