import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Package, Plus, RefreshCw, Trash2 } from 'lucide-react';
import OwnerLayout from '../OwnerLayout';
import { useActiveOwnerVenue } from '../../../hooks/useActiveOwnerVenue';
import { ownerOperationsService } from '../../../services/ownerOperationsService';
import { useToast } from '../../../context/ToastContext';
import { getApiErrorMessage } from '../../../types';
import styles from './OwnerSubFeature.module.css';

const formatVnd = (n: number) => `${new Intl.NumberFormat('vi-VN').format(n)} đ`;

export default function OwnerInventoryPage() {
  const { toast } = useToast();
  const queryClient = useQueryClient();
  const { venueId } = useActiveOwnerVenue();

  const { data: products = [], isLoading } = useQuery({
    queryKey: ['owner', 'products', venueId],
    queryFn: () => ownerOperationsService.getProducts(venueId),
    enabled: Boolean(venueId),
  });

  const [name, setName] = useState('');
  const [category, setCategory] = useState('Đồ uống');
  const [stock, setStock] = useState(10);
  const [costPrice, setCostPrice] = useState(5000);
  const [sellPrice, setSellPrice] = useState(15000);

  const createMutation = useMutation({
    mutationFn: () =>
      ownerOperationsService.createProduct(venueId, {
        name,
        category,
        stock: Number(stock),
        costPrice: Number(costPrice),
        sellPrice: Number(sellPrice),
        lowStockAlert: 5,
      }),
    onSuccess: () => {
      toast.success('Thêm sản phẩm vào kho thành công!');
      setName('');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'products', venueId] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const restockMutation = useMutation({
    mutationFn: (productId: string) => ownerOperationsService.restockProduct(venueId, productId, 10),
    onSuccess: () => {
      toast.success('Đã nhập thêm 10 sản phẩm vào kho.');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'products', venueId] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const deleteMutation = useMutation({
    mutationFn: (productId: string) => ownerOperationsService.deleteProduct(venueId, productId),
    onSuccess: () => {
      toast.success('Đã xóa sản phẩm khỏi kho.');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'products', venueId] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) return;
    createMutation.mutate();
  };

  return (
    <OwnerLayout title="Kho & Dịch vụ" showSystemHeader={true}>
      <div className={styles.wrapper}>
        <div className={styles.card}>
          <h3 className={styles.sectionTitle}>
            <Plus size={18} /> Thêm sản phẩm / dịch vụ mới
          </h3>
          <form className={styles.formStack} onSubmit={handleSubmit}>
            <input
              className={styles.input}
              placeholder="Tên sản phẩm (VD: Nước suối, Quả cầu lông...)"
              value={name}
              onChange={(e) => setName(e.target.value)}
              required
            />
            <select className={styles.select} value={category} onChange={(e) => setCategory(e.target.value)}>
              <option value="Đồ uống">Đồ uống</option>
              <option value="Phụ kiện">Phụ kiện</option>
              <option value="Dịch vụ">Dịch vụ</option>
            </select>
            <div className={styles.grid3}>
              <div>
                <label className={styles.label}>Tồn ban đầu</label>
                <input
                  className={styles.input}
                  type="number"
                  min={0}
                  value={stock}
                  onChange={(e) => setStock(Number(e.target.value))}
                />
              </div>
              <div>
                <label className={styles.label}>Giá vốn (đ)</label>
                <input
                  className={styles.input}
                  type="number"
                  min={0}
                  value={costPrice}
                  onChange={(e) => setCostPrice(Number(e.target.value))}
                />
              </div>
              <div>
                <label className={styles.label}>Giá bán (đ)</label>
                <input
                  className={styles.input}
                  type="number"
                  min={0}
                  value={sellPrice}
                  onChange={(e) => setSellPrice(Number(e.target.value))}
                />
              </div>
            </div>
            <button type="submit" className={styles.primaryBtn} disabled={createMutation.isPending}>
              {createMutation.isPending ? 'Đang lưu...' : 'Thêm vào kho'}
            </button>
          </form>
        </div>

        <div className={styles.card}>
          <h3 className={styles.sectionTitle}>
            <Package size={18} /> Danh sách tồn kho ({products.length})
          </h3>
          {isLoading ? (
            <div className={styles.emptyState}>Đang tải tồn kho...</div>
          ) : products.length === 0 ? (
            <div className={styles.emptyState}>Kho hiện đang trống.</div>
          ) : (
            <div className={styles.list}>
              {products.map((item) => (
                <div key={item.id} className={styles.rowItem}>
                  <div>
                    <div className={styles.itemTitle}>
                      {item.name}{' '}
                      {item.isLowStock && <span className={styles.badgeDanger}>Sắp hết</span>}
                    </div>
                    <div className={styles.itemMeta}>
                      {item.category} • Tồn: <strong>{item.stock}</strong> • Vốn: {formatVnd(item.costPrice)} • Bán:{' '}
                      {formatVnd(item.sellPrice)}
                    </div>
                  </div>
                  <div className={styles.actionsRow}>
                    <button
                      type="button"
                      className={styles.secondaryBtn}
                      onClick={() => restockMutation.mutate(item.id)}
                    >
                      <RefreshCw size={13} /> +10
                    </button>
                    <button
                      type="button"
                      className={styles.dangerBtn}
                      onClick={() => deleteMutation.mutate(item.id)}
                    >
                      <Trash2 size={13} />
                    </button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </OwnerLayout>
  );
}
