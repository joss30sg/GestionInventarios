import { useEffect, useState } from 'react';
import { Header } from '../components/Header';
import { SearchFilter } from '../components/SearchFilter';
import { InventoryCard } from '../components/InventoryCard';
import { AdjustStockModal, AdjustStockTarget } from '../components/AdjustStockModal';
import { MovementHistoryModal } from '../components/MovementHistoryModal';
import { useAuth } from '../context/AuthContext';
import { matchesSearch } from '../utils/search';
import { inventoryApi } from '../services/api';
import './InventoryPage.css';

interface Inventory {
  id: number;
  productId: number;
  productName: string;
  category: string;
  quantityOnHand: number;
  quantityReserved: number;
  quantityOnOrder: number;
  availableQuantity: number;
  reorderLevel: number;
  status: string;
}

export function InventoryPage() {
  const [inventories, setInventories] = useState<Inventory[]>([]);
  const [filteredInventories, setFilteredInventories] = useState<Inventory[]>([]);
  const [categories, setCategories] = useState<string[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [searchTerm, setSearchTerm] = useState('');
  const [selectedCategory, setSelectedCategory] = useState('');
  const [adjustTarget, setAdjustTarget] = useState<AdjustStockTarget | null>(null);
  const [historyTarget, setHistoryTarget] = useState<{ productId: number; productName: string } | null>(null);
  const [successMessage, setSuccessMessage] = useState('');
  const { isAdmin } = useAuth();

  useEffect(() => {
    loadInventories();
  }, []);

  const loadInventories = async () => {
    try {
      setLoading(true);
      setError('');
      const response = await inventoryApi.getAll();
      const responseData = response.data;
      const data: Inventory[] = Array.isArray(responseData?.data) 
        ? responseData.data 
        : Array.isArray(responseData) 
          ? responseData 
          : [];
      
      setInventories(data);
      
      const uniqueCategories = Array.from(
        new Set(data.map((item: Inventory) => item.category))
      ) as string[];
      setCategories(uniqueCategories.sort());
      
      filterInventories(data, searchTerm, selectedCategory);
    } catch (err: any) {
      setError('Error al cargar el inventario');
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  const filterInventories = (
    items: Inventory[],
    search: string,
    category: string
  ) => {
    let filtered = items;

    if (search) {
      filtered = filtered.filter((item) => matchesSearch(item.productName, search));
    }

    if (category) {
      filtered = filtered.filter((item) => item.category === category);
    }

    setFilteredInventories(filtered);
  };

  const handleSearch = (term: string) => {
    setSearchTerm(term);
    filterInventories(inventories, term, selectedCategory);
  };

  const handleFilter = (category: string) => {
    setSelectedCategory(category);
    filterInventories(inventories, searchTerm, category);
  };

  const handleAdjustSaved = async (message: string) => {
    setAdjustTarget(null);
    setSuccessMessage(message);
    await loadInventories();
  };

  return (
    <div className="inventory-page">
      <Header />

      <main className="page-container">
        <div className="page-header">
          <h2>Gestión de Inventarios</h2>
        </div>

        {error && <div className="error-alert">{error}</div>}
        {successMessage && (
          <div className="success-alert" role="status">
            {successMessage}
            <button type="button" aria-label="Cerrar mensaje" onClick={() => setSuccessMessage('')}>×</button>
          </div>
        )}

        <SearchFilter
          onSearch={handleSearch}
          onFilter={handleFilter}
          categories={categories}
          suggestions={inventories.map((item) => item.productName)}
        />

        {loading ? (
          <div className="loading">
            <div className="spinner"></div>
            <p>Cargando inventarios...</p>
          </div>
        ) : filteredInventories.length === 0 ? (
          <div className="empty-state">
            <p>📭 No se encontraron productos</p>
          </div>
        ) : (
          <div className="inventory-grid">
            {filteredInventories.map((inventory) => (
              <InventoryCard
                key={inventory.id}
                id={inventory.id}
                productName={inventory.productName}
                category={inventory.category}
                quantityOnHand={inventory.quantityOnHand}
                quantityReserved={inventory.quantityReserved}
                availableQuantity={inventory.availableQuantity}
                reorderLevel={inventory.reorderLevel}
                status={inventory.status}
                onAdjust={
                  isAdmin
                    ? () => setAdjustTarget({
                        productId: inventory.productId,
                        productName: inventory.productName,
                        quantityOnHand: inventory.quantityOnHand,
                      })
                    : undefined
                }
                onViewHistory={
                  isAdmin
                    ? () => setHistoryTarget({ productId: inventory.productId, productName: inventory.productName })
                    : undefined
                }
              />
            ))}
          </div>
        )}

        <div className="page-footer">
          <p>
            {filteredInventories.length} de {inventories.length} productos mostrados
          </p>
        </div>
      </main>

      {historyTarget && (
        <MovementHistoryModal
          productId={historyTarget.productId}
          productName={historyTarget.productName}
          onClose={() => setHistoryTarget(null)}
        />
      )}

      {adjustTarget && (
        <AdjustStockModal
          target={adjustTarget}
          onClose={() => setAdjustTarget(null)}
          onSaved={handleAdjustSaved}
        />
      )}
    </div>
  );
}
