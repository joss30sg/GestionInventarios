import React, { useId, useMemo, useState } from 'react';
import { findSuggestions, matchIndex, normalize } from '../utils/search';
import './SearchFilter.css';

interface SearchFilterProps {
  onSearch: (term: string) => void;
  onFilter: (category: string) => void;
  categories: string[];
  /** Nombres que se ofrecen como sugerencias mientras se escribe */
  suggestions?: string[];
}

function highlight(name: string, term: string) {
  const query = term.trim();
  const index = matchIndex(name, query);
  if (index < 0) return name;
  const end = index + query.length;
  return (
    <>
      {name.slice(0, index)}
      <mark>{name.slice(index, end)}</mark>
      {name.slice(end)}
    </>
  );
}

export function SearchFilter({ onSearch, onFilter, categories, suggestions = [] }: SearchFilterProps) {
  const [searchTerm, setSearchTerm] = useState('');
  const [selectedCategory, setSelectedCategory] = useState('');
  const [open, setOpen] = useState(false);
  const [activeIndex, setActiveIndex] = useState(-1);
  const listId = useId();

  const matches = useMemo(() => findSuggestions(suggestions, searchTerm), [suggestions, searchTerm]);
  const exactMatch = matches.length === 1 && normalize(matches[0]) === normalize(searchTerm.trim());
  const showList = open && matches.length > 0 && !exactMatch;

  const updateSearch = (term: string) => {
    setSearchTerm(term);
    onSearch(term);
  };

  const handleSearch = (e: React.ChangeEvent<HTMLInputElement>) => {
    updateSearch(e.target.value);
    setOpen(true);
    setActiveIndex(-1);
  };

  const selectSuggestion = (name: string) => {
    updateSearch(name);
    setOpen(false);
    setActiveIndex(-1);
  };

  const handleKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Escape') {
      setOpen(false);
      return;
    }
    if (!showList) {
      if (e.key === 'ArrowDown' && matches.length > 0) setOpen(true);
      return;
    }
    if (e.key === 'ArrowDown') {
      e.preventDefault();
      setActiveIndex(i => (i + 1) % matches.length);
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setActiveIndex(i => (i <= 0 ? matches.length - 1 : i - 1));
    } else if (e.key === 'Enter' && activeIndex >= 0) {
      e.preventDefault();
      selectSuggestion(matches[activeIndex]);
    }
  };

  const handleFilter = (e: React.ChangeEvent<HTMLSelectElement>) => {
    const category = e.target.value;
    setSelectedCategory(category);
    onFilter(category);
  };

  return (
    <div className="search-filter">
      <div className="search-container">
        <input
          type="text"
          placeholder="🔍 Buscar producto..."
          aria-label="Buscar producto"
          role="combobox"
          aria-autocomplete="list"
          aria-expanded={showList}
          aria-controls={listId}
          aria-activedescendant={showList && activeIndex >= 0 ? `${listId}-${activeIndex}` : undefined}
          autoComplete="off"
          value={searchTerm}
          onChange={handleSearch}
          onKeyDown={handleKeyDown}
          onFocus={() => setOpen(true)}
          onBlur={() => setOpen(false)}
          className="search-input"
        />
        {searchTerm && (
          <button
            type="button"
            className="search-clear"
            aria-label="Limpiar búsqueda"
            onMouseDown={e => e.preventDefault()}
            onClick={() => selectSuggestion('')}
          >
            ×
          </button>
        )}
        {showList && (
          <ul id={listId} role="listbox" className="search-suggestions">
            {matches.map((name, index) => (
              <li
                key={name}
                id={`${listId}-${index}`}
                role="option"
                aria-label={name}
                aria-selected={index === activeIndex}
                className={index === activeIndex ? 'active' : ''}
                // mousedown en lugar de click: se ejecuta antes de que el input pierda el foco
                onMouseDown={e => {
                  e.preventDefault();
                  selectSuggestion(name);
                }}
              >
                {highlight(name, searchTerm)}
              </li>
            ))}
          </ul>
        )}
      </div>

      <div className="filter-container">
        <select
          value={selectedCategory}
          onChange={handleFilter}
          className="filter-select"
          aria-label="Filtrar por categoría"
        >
          <option value="">Todas las categorías</option>
          {categories.map((cat) => (
            <option key={cat} value={cat}>
              {cat}
            </option>
          ))}
        </select>
      </div>
    </div>
  );
}
