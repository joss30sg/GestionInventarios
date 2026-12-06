import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, it, expect, vi } from 'vitest';
import { AdjustStockModal } from './AdjustStockModal';
import { inventoryApi } from '../services/api';

vi.mock('../services/api', () => ({
  inventoryApi: { adjustInventory: vi.fn() },
}));

const adjustInventory = vi.mocked(inventoryApi.adjustInventory);

describe('AdjustStockModal', () => {
  const target = { productId: 3, productName: 'Laptop', quantityOnHand: 10 };

  beforeEach(() => {
    adjustInventory.mockReset();
  });

  const renderModal = () => {
    const onSaved = vi.fn();
    const onClose = vi.fn();
    render(<AdjustStockModal target={target} onSaved={onSaved} onClose={onClose} />);
    return { onSaved, onClose, user: userEvent.setup() };
  };

  it('muestra la cantidad actual y calcula la diferencia', async () => {
    const { user } = renderModal();

    const quantity = screen.getByLabelText('Nueva cantidad');
    expect(quantity).toHaveValue(10);

    await user.clear(quantity);
    await user.type(quantity, '4');
    expect(screen.getByText('-6')).toBeInTheDocument();
  });

  it('exige un motivo de al menos 5 caracteres', async () => {
    const { user } = renderModal();

    await user.clear(screen.getByLabelText('Nueva cantidad'));
    await user.type(screen.getByLabelText('Nueva cantidad'), '12');
    await user.click(screen.getByRole('button', { name: 'Guardar ajuste' }));

    expect(screen.getByRole('alert')).toHaveTextContent('al menos 5 caracteres');
    expect(adjustInventory).not.toHaveBeenCalled();
  });

  it('no envía nada si la cantidad no cambia', async () => {
    const { user } = renderModal();

    await user.type(screen.getByLabelText('Motivo *'), 'Conteo físico');
    await user.click(screen.getByRole('button', { name: 'Guardar ajuste' }));

    expect(screen.getByRole('alert')).toHaveTextContent('igual a la actual');
    expect(adjustInventory).not.toHaveBeenCalled();
  });

  it('envía el ajuste y avisa con la diferencia', async () => {
    adjustInventory.mockResolvedValue({ data: { success: true } } as never);
    const { user, onSaved } = renderModal();

    await user.clear(screen.getByLabelText('Nueva cantidad'));
    await user.type(screen.getByLabelText('Nueva cantidad'), '15');
    await user.type(screen.getByLabelText('Motivo *'), 'Conteo físico');
    await user.click(screen.getByRole('button', { name: 'Guardar ajuste' }));

    expect(adjustInventory).toHaveBeenCalledWith({
      productId: 3,
      newQuantity: 15,
      expectedQuantity: 10,
      reason: 'Conteo físico',
      notes: '',
    });
    expect(onSaved).toHaveBeenCalledWith('Stock de "Laptop" ajustado a 15 (+5).');
  });

  it('muestra el error de validación que devuelve la API', async () => {
    adjustInventory.mockRejectedValue({
      response: { status: 400, data: { errors: [{ field: 'NewQuantity', message: 'La cantidad no puede ser negativa' }] } },
    });
    const { user, onSaved } = renderModal();

    await user.clear(screen.getByLabelText('Nueva cantidad'));
    await user.type(screen.getByLabelText('Nueva cantidad'), '8');
    await user.type(screen.getByLabelText('Motivo *'), 'Producto dañado');
    await user.click(screen.getByRole('button', { name: 'Guardar ajuste' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('La cantidad no puede ser negativa');
    expect(onSaved).not.toHaveBeenCalled();
  });

  it('si otro usuario cambió el stock (409), muestra la cantidad nueva y la usa al reintentar', async () => {
    adjustInventory
      .mockRejectedValueOnce({
        response: { status: 409, data: { message: 'El stock cambió mientras lo editabas: ahora hay 12 unidades.', currentQuantity: 12 } },
      })
      .mockResolvedValueOnce({ data: { success: true } } as never);
    const { user, onSaved } = renderModal();

    await user.clear(screen.getByLabelText('Nueva cantidad'));
    await user.type(screen.getByLabelText('Nueva cantidad'), '15');
    await user.type(screen.getByLabelText('Motivo *'), 'Conteo físico');
    await user.click(screen.getByRole('button', { name: 'Guardar ajuste' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('ahora hay 12 unidades');
    expect(screen.getByText('12')).toBeInTheDocument();
    expect(screen.getByText('+3')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Guardar ajuste' }));
    expect(adjustInventory).toHaveBeenLastCalledWith(expect.objectContaining({ expectedQuantity: 12, newQuantity: 15 }));
    expect(onSaved).toHaveBeenCalledWith('Stock de "Laptop" ajustado a 15 (+3).');
  });

  it('cierra con el botón Cancelar', async () => {
    const { user, onClose } = renderModal();

    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(onClose).toHaveBeenCalled();
  });
});
