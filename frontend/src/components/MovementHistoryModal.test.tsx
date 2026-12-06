import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, it, expect, vi } from 'vitest';
import { MovementHistoryModal } from './MovementHistoryModal';
import { inventoryApi } from '../services/api';

vi.mock('../services/api', () => ({
  inventoryApi: { getMovements: vi.fn() },
}));

const getMovements = vi.mocked(inventoryApi.getMovements);

const page = (data: unknown[], totalPages = 1) =>
  ({ data: { success: true, data: { data, pagination: { page: 1, pageSize: 10, totalPages, totalItems: data.length } } } }) as never;

describe('MovementHistoryModal', () => {
  beforeEach(() => {
    getMovements.mockReset();
  });

  it('lista los movimientos con tipo traducido, cambio y saldo', async () => {
    getMovements.mockResolvedValue(page([
      { id: 2, movementType: 'Adjustment', quantity: 2, balanceBefore: 10, balanceAfter: 8, notes: 'Diferencia', adjustmentReason: 'Conteo físico', createdAt: '2026-12-01T15:00:00', createdBy: 'admin' },
      { id: 1, movementType: 'Purchase', quantity: 10, balanceBefore: 0, balanceAfter: 10, notes: 'Compra inicial', createdAt: '2026-11-20T10:00:00', createdBy: 'sistema' },
    ]));

    render(<MovementHistoryModal productId={7} productName="Laptop" onClose={vi.fn()} />);

    const rows = await screen.findAllByRole('row');
    expect(getMovements).toHaveBeenCalledWith({ productId: 7, page: 1, pageSize: 10 });
    expect(within(rows[1]).getByText('Ajuste')).toBeInTheDocument();
    expect(within(rows[1]).getByText('-2')).toBeInTheDocument();
    expect(within(rows[1]).getByText('10 → 8')).toBeInTheDocument();
    expect(within(rows[1]).getByText('Conteo físico')).toBeInTheDocument();
    expect(within(rows[2]).getByText('Compra')).toBeInTheDocument();
    expect(within(rows[2]).getByText('+10')).toBeInTheDocument();
  });

  it('avisa cuando no hay movimientos', async () => {
    getMovements.mockResolvedValue(page([]));

    render(<MovementHistoryModal productId={7} productName="Laptop" onClose={vi.fn()} />);

    expect(await screen.findByText('Este producto aún no tiene movimientos.')).toBeInTheDocument();
  });

  it('pagina con los botones Anterior y Siguiente', async () => {
    const movement = { id: 1, movementType: 'Sale', quantity: 1, balanceBefore: 5, balanceAfter: 4, notes: '', createdAt: '2026-12-01T10:00:00', createdBy: 'admin' };
    getMovements.mockResolvedValue(page([movement], 3));
    const user = userEvent.setup();

    render(<MovementHistoryModal productId={7} productName="Laptop" onClose={vi.fn()} />);

    expect(await screen.findByText('Página 1 de 3')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Siguiente →' }));

    expect(getMovements).toHaveBeenLastCalledWith({ productId: 7, page: 2, pageSize: 10 });
    expect(await screen.findByText('Página 2 de 3')).toBeInTheDocument();
  });

  it('muestra un error si la API falla', async () => {
    getMovements.mockRejectedValue(new Error('500'));

    render(<MovementHistoryModal productId={7} productName="Laptop" onClose={vi.fn()} />);

    expect(await screen.findByRole('alert')).toHaveTextContent('No se pudo cargar el historial');
  });
});
