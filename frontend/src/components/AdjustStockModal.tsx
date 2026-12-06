import React, { useState } from 'react';
import { inventoryApi } from '../services/api';
import './AdjustStockModal.css';

export interface AdjustStockTarget {
  productId: number;
  productName: string;
  quantityOnHand: number;
}

interface AdjustStockModalProps {
  target: AdjustStockTarget;
  onClose: () => void;
  onSaved: (message: string) => void;
}

const MAX_QUANTITY = 999999;
const REASONS = ['Conteo físico', 'Producto dañado', 'Devolución de cliente', 'Corrección de registro'];

function getErrorMessage(err: any): string {
  const data = err?.response?.data;
  if (err?.response?.status === 403) return 'Solo un administrador puede ajustar el stock.';
  if (Array.isArray(data?.errors) && data.errors.length > 0) {
    return data.errors.map((e: { message: string }) => e.message).join(' ');
  }
  return data?.message || 'No se pudo registrar el ajuste. Inténtalo de nuevo.';
}

export function AdjustStockModal({ target, onClose, onSaved }: AdjustStockModalProps) {
  // Cantidad actual conocida: si otro usuario la cambia (409), se actualiza con la que informa la API
  const [currentQuantity, setCurrentQuantity] = useState(target.quantityOnHand);
  const [newQuantity, setNewQuantity] = useState(String(target.quantityOnHand));
  const [reason, setReason] = useState('');
  const [notes, setNotes] = useState('');
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  const quantity = Number(newQuantity);
  const isValidQuantity = newQuantity !== '' && Number.isInteger(quantity) && quantity >= 0 && quantity <= MAX_QUANTITY;
  const difference = isValidQuantity ? quantity - currentQuantity : 0;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');

    if (!isValidQuantity) {
      setError(`La nueva cantidad debe ser un número entero entre 0 y ${MAX_QUANTITY}.`);
      return;
    }
    if (difference === 0) {
      setError('La nueva cantidad es igual a la actual: no hay nada que ajustar.');
      return;
    }
    if (reason.trim().length < 5) {
      setError('El motivo debe tener al menos 5 caracteres.');
      return;
    }

    try {
      setSaving(true);
      await inventoryApi.adjustInventory({
        productId: target.productId,
        newQuantity: quantity,
        expectedQuantity: currentQuantity,
        reason: reason.trim(),
        notes: notes.trim(),
      });
      const sign = difference > 0 ? '+' : '';
      onSaved(`Stock de "${target.productName}" ajustado a ${quantity} (${sign}${difference}).`);
    } catch (err: any) {
      const latest = err?.response?.data?.currentQuantity;
      if (err?.response?.status === 409 && typeof latest === 'number') {
        setCurrentQuantity(latest);
      }
      setError(getErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="adjust-overlay" onClick={onClose}>
      <div
        className="adjust-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="adjust-title"
        onClick={e => e.stopPropagation()}
      >
        <h3 id="adjust-title">Ajustar stock</h3>
        <p className="adjust-product">{target.productName}</p>

        <form onSubmit={handleSubmit} noValidate>
          <div className="adjust-quantities">
            <div>
              <span className="adjust-label">Cantidad actual</span>
              <span className="adjust-current">{currentQuantity}</span>
            </div>
            <div>
              <label htmlFor="adjust-new-quantity" className="adjust-label">Nueva cantidad</label>
              <input
                id="adjust-new-quantity"
                type="number"
                min={0}
                max={MAX_QUANTITY}
                step={1}
                value={newQuantity}
                onChange={e => setNewQuantity(e.target.value)}
                autoFocus
                required
              />
            </div>
            <div>
              <span className="adjust-label">Diferencia</span>
              <span className={`adjust-difference ${difference > 0 ? 'up' : difference < 0 ? 'down' : ''}`}>
                {difference > 0 ? `+${difference}` : difference}
              </span>
            </div>
          </div>

          <label htmlFor="adjust-reason" className="adjust-label">Motivo *</label>
          <input
            id="adjust-reason"
            list="adjust-reasons"
            value={reason}
            onChange={e => setReason(e.target.value)}
            placeholder="Ej: Conteo físico"
            maxLength={500}
            required
          />
          <datalist id="adjust-reasons">
            {REASONS.map(r => <option key={r} value={r} />)}
          </datalist>

          <label htmlFor="adjust-notes" className="adjust-label">Notas (opcional)</label>
          <textarea
            id="adjust-notes"
            value={notes}
            onChange={e => setNotes(e.target.value)}
            rows={2}
            maxLength={500}
          />

          {error && <div className="adjust-error" role="alert">{error}</div>}

          <div className="adjust-actions">
            <button type="button" className="adjust-cancel" onClick={onClose} disabled={saving}>Cancelar</button>
            <button type="submit" className="adjust-save" disabled={saving}>
              {saving ? 'Guardando...' : 'Guardar ajuste'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
