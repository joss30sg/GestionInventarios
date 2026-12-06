import { describe, it, expect } from 'vitest';
import { findSuggestions, matchesSearch, matchIndex } from './search';

const products = [
  'Audífonos Bluetooth',
  'Cable HDMI 2m',
  'Escritorio Ajustable',
  'Laptop HP ProBook',
  'Monitor Samsung 27"',
  'Mouse Inalámbrico',
  'Teclado Mecánico Logitech',
];

describe('búsqueda de productos', () => {
  it('con una letra muestra los nombres con una palabra que empieza por ella', () => {
    expect(findSuggestions(products, 'a')).toEqual(['Audífonos Bluetooth', 'Escritorio Ajustable']);
    expect(findSuggestions(products, 'M')).toEqual(['Monitor Samsung 27"', 'Mouse Inalámbrico', 'Teclado Mecánico Logitech']);
  });

  it('afina el resultado al escribir más letras', () => {
    expect(findSuggestions(products, 'mo')).toEqual(['Monitor Samsung 27"', 'Mouse Inalámbrico']);
    expect(findSuggestions(products, 'mou')).toEqual(['Mouse Inalámbrico']);
  });

  it('ignora mayúsculas y tildes', () => {
    expect(findSuggestions(products, 'AUDI')).toEqual(['Audífonos Bluetooth']);
    expect(findSuggestions(products, 'inalam')).toEqual(['Mouse Inalámbrico']);
  });

  it('desde dos letras encuentra texto dentro de una palabra', () => {
    expect(findSuggestions(products, 'top')).toEqual(['Laptop HP ProBook']);
    expect(matchesSearch('Laptop HP ProBook', 'o')).toBe(false);
  });

  it('un término vacío coincide con todo y no sugiere nada', () => {
    expect(matchesSearch('Cable HDMI 2m', '')).toBe(true);
    expect(findSuggestions(products, '  ')).toEqual([]);
  });

  it('indica dónde resaltar la coincidencia', () => {
    expect(matchIndex('Escritorio Ajustable', 'aju')).toBe(11);
    expect(matchIndex('Audífonos Bluetooth', 'audi')).toBe(0);
  });
});
