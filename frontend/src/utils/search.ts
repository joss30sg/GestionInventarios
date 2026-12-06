// Búsqueda de productos por nombre, sin distinguir mayúsculas ni tildes.
// Con una sola letra solo cuentan los inicios de palabra ("A" → "Audífonos", "Escritorio Ajustable");
// desde dos letras también se aceptan coincidencias dentro de una palabra.

export function normalize(text: string): string {
  return text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
}

interface Match {
  rank: number;
  index: number;
}

function findMatch(name: string, term: string): Match | null {
  const query = normalize(term.trim());
  if (!query) return { rank: 0, index: -1 };

  const text = normalize(name);
  if (text.startsWith(query)) return { rank: 1, index: 0 };

  const wordStart = new RegExp(`(^|[^a-z0-9])${query.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}`).exec(text);
  if (wordStart) return { rank: 2, index: wordStart.index + wordStart[1].length };

  if (query.length >= 2) {
    const index = text.indexOf(query);
    if (index >= 0) return { rank: 3, index };
  }
  return null;
}

/** Indica si el nombre coincide con lo escrito; un término vacío coincide con todo */
export function matchesSearch(name: string, term: string): boolean {
  return findMatch(name, term) !== null;
}

/** Posición del texto coincidente dentro del nombre, para resaltarlo (-1 si no hay) */
export function matchIndex(name: string, term: string): number {
  return findMatch(name, term)?.index ?? -1;
}

/** Sugerencias ordenadas: primero las que empiezan con el texto, luego inicio de palabra, luego el resto */
export function findSuggestions(names: string[], term: string, limit = 8): string[] {
  if (!term.trim()) return [];
  return Array.from(new Set(names))
    .map(name => ({ name, match: findMatch(name, term) }))
    .filter((item): item is { name: string; match: Match } => item.match !== null)
    .sort((a, b) => a.match.rank - b.match.rank || a.name.localeCompare(b.name, 'es'))
    .slice(0, limit)
    .map(item => item.name);
}
