import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, it, expect, vi } from 'vitest';
import { InventoryCard } from './InventoryCard';

describe('InventoryCard', () => {
  const defaultProps = {
    id: 1,
    productName: 'Producto Test',
    category: 'Electrónica',
    quantityOnHand: 50,
    quantityReserved: 10,
    availableQuantity: 40,
    reorderLevel: 20,
    status: 'OK',
  };

  it('renders product name and category', () => {
    render(<InventoryCard {...defaultProps} />);
    expect(screen.getByText('Producto Test')).toBeInTheDocument();
    expect(screen.getByText(/Electrónica/)).toBeInTheDocument();
  });

  it('displays stock quantities correctly', () => {
    render(<InventoryCard {...defaultProps} />);
    expect(screen.getByText('50')).toBeInTheDocument();
    expect(screen.getByText('10')).toBeInTheDocument();
    expect(screen.getByText('40')).toBeInTheDocument();
    expect(screen.getByText('20')).toBeInTheDocument();
  });

  it('shows status badge with correct text', () => {
    render(<InventoryCard {...defaultProps} />);
    expect(screen.getByText('En stock')).toBeInTheDocument();
  });

  it('applies correct CSS class for LOW status', () => {
    render(<InventoryCard {...defaultProps} status="LOW" />);
    const badge = screen.getByText('Stock bajo');
    expect(badge.className).toContain('status-low');
  });

  it('applies correct CSS class for OUT_OF_STOCK status', () => {
    render(<InventoryCard {...defaultProps} status="OUT_OF_STOCK" />);
    const badge = screen.getByText('Agotado');
    expect(badge.className).toContain('status-out');
  });

  it('shows the adjust stock button and calls onAdjust when clicked', async () => {
    const onAdjust = vi.fn();
    render(<InventoryCard {...defaultProps} onAdjust={onAdjust} />);

    await userEvent.setup().click(screen.getByRole('button', { name: 'Ajustar stock' }));
    expect(onAdjust).toHaveBeenCalledTimes(1);
  });

  it('shows the history button and calls onViewHistory when clicked', async () => {
    const onViewHistory = vi.fn();
    render(<InventoryCard {...defaultProps} onViewHistory={onViewHistory} />);

    await userEvent.setup().click(screen.getByRole('button', { name: 'Historial' }));
    expect(onViewHistory).toHaveBeenCalledTimes(1);
  });

  it('hides the adjust stock button when onAdjust is not provided', () => {
    render(<InventoryCard {...defaultProps} />);
    expect(screen.queryByRole('button', { name: 'Ajustar stock' })).not.toBeInTheDocument();
  });

  it('renders stock labels', () => {
    render(<InventoryCard {...defaultProps} />);
    expect(screen.getByText('En almacén')).toBeInTheDocument();
    expect(screen.getByText('Reservado')).toBeInTheDocument();
    expect(screen.getByText('Disponible')).toBeInTheDocument();
    expect(screen.getByText('Mínimo')).toBeInTheDocument();
  });
});
