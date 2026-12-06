import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, it, expect, vi } from 'vitest';
import { SearchFilter } from './SearchFilter';

describe('SearchFilter', () => {
  const defaultProps = {
    onSearch: vi.fn(),
    onFilter: vi.fn(),
    categories: ['Electrónica', 'Alimentos', 'Ropa'],
  };

  it('renders search input with placeholder', () => {
    render(<SearchFilter {...defaultProps} />);
    expect(screen.getByPlaceholderText(/Buscar producto/)).toBeInTheDocument();
  });

  it('renders category dropdown with all options', () => {
    render(<SearchFilter {...defaultProps} />);
    expect(screen.getByText('Todas las categorías')).toBeInTheDocument();
    expect(screen.getByText('Electrónica')).toBeInTheDocument();
    expect(screen.getByText('Alimentos')).toBeInTheDocument();
    expect(screen.getByText('Ropa')).toBeInTheDocument();
  });

  it('calls onSearch when typing in search input', async () => {
    const onSearch = vi.fn();
    const user = userEvent.setup();
    render(<SearchFilter {...defaultProps} onSearch={onSearch} />);

    await user.type(screen.getByPlaceholderText(/Buscar producto/), 'test');
    expect(onSearch).toHaveBeenCalled();
  });

  it('calls onFilter when selecting a category', async () => {
    const onFilter = vi.fn();
    const user = userEvent.setup();
    render(<SearchFilter {...defaultProps} onFilter={onFilter} />);

    await user.selectOptions(screen.getByLabelText('Filtrar por categoría'), 'Electrónica');
    expect(onFilter).toHaveBeenCalledWith('Electrónica');
  });

  describe('autocompletado', () => {
    const suggestions = ['Teclado', 'Monitor', 'Tablet', 'Mouse inalámbrico', 'Laptop'];

    it('muestra sugerencias al escribir, primero las que empiezan con el texto', async () => {
      const user = userEvent.setup();
      render(<SearchFilter {...defaultProps} suggestions={suggestions} />);

      await user.type(screen.getByRole('combobox', { name: 'Buscar producto' }), 'la');

      const options = within(screen.getByRole('listbox')).getAllByRole('option').map(o => o.textContent);
      expect(options).toEqual(['Laptop', 'Mouse inalámbrico', 'Teclado']);
    });

    it('no muestra sugerencias si el campo está vacío', async () => {
      const user = userEvent.setup();
      render(<SearchFilter {...defaultProps} suggestions={suggestions} />);

      await user.click(screen.getByRole('combobox', { name: 'Buscar producto' }));

      expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
    });

    it('al hacer clic en una sugerencia la usa como búsqueda', async () => {
      const onSearch = vi.fn();
      const user = userEvent.setup();
      render(<SearchFilter {...defaultProps} onSearch={onSearch} suggestions={suggestions} />);

      const input = screen.getByRole('combobox', { name: 'Buscar producto' });
      await user.type(input, 'mo');
      await user.click(screen.getByRole('option', { name: 'Monitor' }));

      expect(input).toHaveValue('Monitor');
      expect(onSearch).toHaveBeenLastCalledWith('Monitor');
      expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
    });

    it('permite elegir con las flechas y Enter, y cerrar con Escape', async () => {
      const user = userEvent.setup();
      render(<SearchFilter {...defaultProps} suggestions={suggestions} />);

      const input = screen.getByRole('combobox', { name: 'Buscar producto' });
      await user.type(input, 't');
      await user.keyboard('{ArrowDown}{ArrowDown}{Enter}');
      expect(input).toHaveValue('Teclado');

      await user.clear(input);
      await user.type(input, 'm');
      expect(screen.getByRole('listbox')).toBeInTheDocument();
      await user.keyboard('{Escape}');
      expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
    });

    it('el botón limpiar borra la búsqueda', async () => {
      const onSearch = vi.fn();
      const user = userEvent.setup();
      render(<SearchFilter {...defaultProps} onSearch={onSearch} suggestions={suggestions} />);

      const input = screen.getByRole('combobox', { name: 'Buscar producto' });
      await user.type(input, 'lap');
      await user.click(screen.getByRole('button', { name: 'Limpiar búsqueda' }));

      expect(input).toHaveValue('');
      expect(onSearch).toHaveBeenLastCalledWith('');
    });
  });
});
