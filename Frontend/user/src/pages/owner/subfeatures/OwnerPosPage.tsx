import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Layers, Plus, ShoppingCart, Trash2 } from 'lucide-react';
import OwnerLayout from '../OwnerLayout';
import { useActiveOwnerVenue } from '../../../hooks/useActiveOwnerVenue';
import { useCourts } from '../../../hooks/queries/useOwnerQueries';
import { ownerOperationsService } from '../../../services/ownerOperationsService';
import { useToast } from '../../../context/ToastContext';
import { getApiErrorMessage } from '../../../types';
import type { VenueProductDto } from '../../../types/ownerOperations';
import styles from './OwnerSubFeature.module.css';

interface CartItem {
  product: VenueProductDto;
  quantity: number;
}

const formatVnd = (n: number) => `${new Intl.NumberFormat('vi-VN').format(n)} đ`;

export default function OwnerPosPage() {
  const { toast } = useToast();
  const queryClient = useQueryClient();
  const { venueId } = useActiveOwnerVenue();
  const { data: courts = [] } = useCourts(venueId);

  const { data: products = [], isLoading } = useQuery({
    queryKey: ['owner', 'products', venueId],
    queryFn: () => ownerOperationsService.getProducts(venueId),
    enabled: Boolean(venueId),
  });

  const [selectedCourtId, setSelectedCourtId] = useState<string>('');
  const [cart, setCart] = useState<CartItem[]>([]);

  const checkoutMutation = useMutation({
    mutationFn: () =>
      ownerOperationsService.createPosOrder(venueId, {
        courtId: selectedCourtId || null,
        status: 'PAID',
        items: cart.map((c) => ({ productId: c.product.id, quantity: c.quantity })),
      }),
    onSuccess: (order) => {
      toast.success(`Thanh toán thành công! Tổng tiền: ${formatVnd(order.totalAmount)}`);
      setCart([]);
      void queryClient.invalidateQueries({ queryKey: ['owner', 'products', venueId] });
      void queryClient.invalidateQueries({ queryKey: ['owner', 'pos-orders', venueId] });
      void queryClient.invalidateQueries({ queryKey: ['owner', 'analytics', venueId] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const addToCart = (product: VenueProductDto) => {
    setCart((prev) => {
      const existing = prev.find((i) => i.product.id === product.id);
      if (existing) {
        if (existing.quantity >= product.stock) {
          toast.error(`Chỉ còn ${product.stock} sản phẩm trong kho.`);
          return prev;
        }
        return prev.map((i) => (i.product.id === product.id ? { ...i, quantity: i.quantity + 1 } : i));
      }
      if (product.stock <= 0) {
        toast.error('Sản phẩm đã hết hàng.');
        return prev;
      }
      return [...prev, { product, quantity: 1 }];
    });
  };

  const removeFromCart = (productId: string) => {
    setCart((prev) => prev.filter((i) => i.product.id !== productId));
  };

  const cartTotal = cart.reduce((sum, i) => sum + i.product.sellPrice * i.quantity, 0);

  return (
    <OwnerLayout title="Bán hàng tại quầy (POS)" showSystemHeader={true}>
      <div className={styles.wrapper}>
        <div className={styles.card}>
          <label className={styles.label}>Ghi nhận cho sân con (tùy chọn):</label>
          <select
            className={styles.select}
            value={selectedCourtId}
            onChange={(e) => setSelectedCourtId(e.target.value)}
          >
            <option value="">Khách vãng lai / Không gắn sân</option>
            {courts.map((c) => (
              <option key={c.id} value={c.id}>
                {c.courtName} ({c.sportType})
              </option>
            ))}
          </select>
        </div>

        <div className={styles.card}>
          <h3 className={styles.sectionTitle}>
            <Layers size={18} /> Danh mục sản phẩm trong kho
          </h3>
          {isLoading ? (
            <div className={styles.emptyState}>Đang tải danh sách sản phẩm...</div>
          ) : products.length === 0 ? (
            <div className={styles.emptyState}>Chưa có sản phẩm nào. Hãy vào mục "Kho & Dịch vụ" để thêm hàng.</div>
          ) : (
            <div className={styles.list}>
              {products.map((p) => (
                <div key={p.id} className={styles.rowItem}>
                  <div>
                    <div className={styles.itemTitle}>{p.name}</div>
                    <div className={styles.itemMeta}>
                      {p.category} • {formatVnd(p.sellPrice)} • Tồn kho: {p.stock}
                    </div>
                  </div>
                  <button
                    type="button"
                    className={styles.primaryBtn}
                    disabled={p.stock <= 0}
                    onClick={() => addToCart(p)}
                  >
                    <Plus size={14} /> Thêm
                  </button>
                </div>
              ))}
            </div>
          )}
        </div>

        <div className={styles.cardHighlight}>
          <h3 className={styles.sectionTitle}>
            <ShoppingCart size={18} /> Giỏ hàng hiện tại
          </h3>
          {cart.length === 0 ? (
            <div className={styles.emptyState}>Chưa có sản phẩm nào trong giỏ hàng.</div>
          ) : (
            <>
              <div className={styles.list}>
                {cart.map((item) => (
                  <div key={item.product.id} className={styles.rowItem}>
                    <div>
                      <div className={styles.itemTitle}>{item.product.name}</div>
                      <div className={styles.itemMeta}>
                        {formatVnd(item.product.sellPrice)} × {item.quantity}
                      </div>
                    </div>
                    <div className={styles.actionsRow}>
                      <span className={styles.itemTitle}>{formatVnd(item.product.sellPrice * item.quantity)}</span>
                      <button
                        type="button"
                        className={styles.dangerBtn}
                        onClick={() => removeFromCart(item.product.id)}
                      >
                        <Trash2 size={14} />
                      </button>
                    </div>
                  </div>
                ))}
              </div>
              <div className={styles.totalBar}>
                <span className={styles.itemTitle}>Tổng hóa đơn:</span>
                <span className={styles.totalAmount}>{formatVnd(cartTotal)}</span>
              </div>
              <button
                type="button"
                className={styles.primaryBtn}
                disabled={checkoutMutation.isPending}
                onClick={() => checkoutMutation.mutate()}
              >
                {checkoutMutation.isPending ? 'Đang xử lý...' : 'Thanh toán hóa đơn'}
              </button>
            </>
          )}
        </div>
      </div>
    </OwnerLayout>
  );
}
