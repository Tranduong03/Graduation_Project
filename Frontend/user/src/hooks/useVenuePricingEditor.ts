import { useEffect, useState } from 'react';
import { useToast } from '../context/ToastContext';
import { useUpsertPriceRules } from './mutations/useOwnerMutations';
import type { OwnerVenueDto, PriceRuleDto, UpsertPriceRuleDto } from '../types/venue';
import { formatOperatingHour, mapDefaultHoursToOperating } from '../utils/time';

export interface PricingGroupRow {
  key: string;
  startHour: string;
  endHour: string;
  dayOfWeek: number | null;
  fixedPrice: number;
  casualPrice: number;
  isEditing: boolean;
  timeDisplay: string;
}

export type PricingGroupedState = Record<string, PricingGroupRow[]>;

function buildGroupedPricing(
  venue: OwnerVenueDto,
  priceRules: PriceRuleDto[]
): { grouped: PricingGroupedState; defaultSport: string } {
  const defaultSport =
    venue.sportTypes && venue.sportTypes.length > 0 ? venue.sportTypes[0] : 'Cầu lông';
  const tempPricingData: PricingGroupedState = {};

  if (priceRules.length > 0) {
    priceRules.forEach((rule) => {
      const sport = (rule.sportType && rule.sportType.trim()) || defaultSport;
      if (!tempPricingData[sport]) {
        tempPricingData[sport] = [];
      }

      const ruleStart = rule.startHour || '00:00';
      const ruleEnd = rule.endHour || '23:59';
      const { start: startStr, end: endStr } = mapDefaultHoursToOperating(
        ruleStart,
        ruleEnd,
        venue.operatingStartHour,
        venue.operatingEndHour
      );

      const key = `${startStr}_${endStr}_${rule.dayOfWeek}`;

      let row = tempPricingData[sport].find((r) => r.key === key);
      if (!row) {
        row = {
          key,
          startHour: startStr,
          endHour: endStr,
          dayOfWeek: rule.dayOfWeek,
          fixedPrice: 0,
          casualPrice: 0,
          isEditing: false,
          timeDisplay: `${formatOperatingHour(startStr)} - ${formatOperatingHour(endStr)}`,
        };
        tempPricingData[sport].push(row);
      }

      const desc = (rule.description || '').toLowerCase();
      if (desc.includes('cố định') || desc.includes('co dinh') || desc.includes('cố')) {
        row.fixedPrice = rule.price || 0;
      } else {
        row.casualPrice = rule.price || 0;
      }
    });
  }

  if (!tempPricingData[defaultSport]) {
    const venueStart = venue.operatingStartHour ? venue.operatingStartHour.substring(0, 5) : '06:00';
    const venueEnd = venue.operatingEndHour ? venue.operatingEndHour.substring(0, 5) : '22:00';
    tempPricingData[defaultSport] = [
      {
        key: `${venueStart}_${venueEnd}_null`,
        startHour: venueStart,
        endHour: venueEnd,
        dayOfWeek: null,
        fixedPrice: 100000,
        casualPrice: 110000,
        isEditing: false,
        timeDisplay: `${formatOperatingHour(venueStart)} - ${formatOperatingHour(venueEnd)}`,
      },
    ];
  }

  const defaultRules = tempPricingData[defaultSport];
  if (venue.sportTypes && venue.sportTypes.length > 0) {
    venue.sportTypes.forEach((sport) => {
      if (sport && sport.trim() && !tempPricingData[sport]) {
        tempPricingData[sport] = defaultRules.map((item) => ({ ...item }));
      }
    });
  }

  return { grouped: tempPricingData, defaultSport };
}

export function useVenuePricingEditor(
  venueId: string,
  venue: OwnerVenueDto | undefined,
  priceRules: PriceRuleDto[] | undefined,
  loadingPrices: boolean,
  enableGreenBodyBg: boolean
) {
  const { toast } = useToast();
  const upsertPricesMutation = useUpsertPriceRules();

  const [pricingData, setPricingData] = useState<PricingGroupedState>({});
  const [initialPricingData, setInitialPricingData] = useState<string>('');
  const [activePricingTab, setActivePricingTab] = useState<string>('');
  const [syncedSignature, setSyncedSignature] = useState<string>('');

  const [isAddModalOpen, setIsAddModalOpen] = useState(false);
  const [isDeleteModalOpen, setIsDeleteModalOpen] = useState(false);
  const [tabToDelete, setTabToDelete] = useState<string>('');
  const [isBackModalOpen, setIsBackModalOpen] = useState(false);

  const incomingSignature =
    venue && priceRules && !loadingPrices
      ? `${venue.id}:${JSON.stringify(venue.sportTypes)}:${JSON.stringify(priceRules)}`
      : '';

  if (incomingSignature && incomingSignature !== syncedSignature && venue && priceRules) {
    const { grouped, defaultSport } = buildGroupedPricing(venue, priceRules);
    setSyncedSignature(incomingSignature);
    setPricingData(grouped);
    if (!initialPricingData) {
      setInitialPricingData(JSON.stringify(grouped));
    }
    if (!activePricingTab || !grouped[activePricingTab]) {
      setActivePricingTab(defaultSport);
    }
  }

  useEffect(() => {
    if (!enableGreenBodyBg) return;
    const originalBodyBg = document.body.style.backgroundColor;
    const originalHtmlBg = document.documentElement.style.backgroundColor;
    document.body.style.backgroundColor = '#2b6139';
    document.documentElement.style.backgroundColor = '#2b6139';
    return () => {
      document.body.style.backgroundColor = originalBodyBg;
      document.documentElement.style.backgroundColor = originalHtmlBg;
    };
  }, [enableGreenBodyBg]);

  const editGroupRow = (idx: number) => {
    if (!activePricingTab || !pricingData[activePricingTab]) return;
    const updated = pricingData[activePricingTab].map((r, i) =>
      i === idx ? { ...r, isEditing: true } : r
    );
    setPricingData({ ...pricingData, [activePricingTab]: updated });
  };

  const updateGroupRow = (
    idx: number,
    field: 'startHour' | 'endHour' | 'fixedPrice' | 'casualPrice',
    value: string | number
  ) => {
    if (!activePricingTab || !pricingData[activePricingTab]) return;
    const updated = pricingData[activePricingTab].map((r, i) => {
      if (i !== idx) return r;
      const u = { ...r, [field]: value } as PricingGroupRow;
      if (field === 'startHour' || field === 'endHour') {
        u.timeDisplay = `${formatOperatingHour(u.startHour)} - ${formatOperatingHour(u.endHour)}`;
      }
      return u;
    });
    setPricingData({ ...pricingData, [activePricingTab]: updated });
  };

  const saveGroupRow = (idx: number) => {
    if (!activePricingTab || !pricingData[activePricingTab]) return;
    const updated = pricingData[activePricingTab].map((r, i) =>
      i === idx ? { ...r, isEditing: false } : r
    );
    setPricingData({ ...pricingData, [activePricingTab]: updated });
  };

  const deleteGroupRow = (idx: number) => {
    if (!activePricingTab || !pricingData[activePricingTab]) return;
    if (window.confirm('Bạn có chắc chắn muốn xóa khung giờ này?')) {
      const updated = pricingData[activePricingTab].filter((_, i) => i !== idx);
      setPricingData({ ...pricingData, [activePricingTab]: updated });
    }
  };

  const addNewGroupRow = () => {
    if (!activePricingTab || !pricingData[activePricingTab]) return;
    const venueStart = venue?.operatingStartHour ? venue.operatingStartHour.substring(0, 5) : '06:00';
    const venueEnd = venue?.operatingEndHour ? venue.operatingEndHour.substring(0, 5) : '22:00';
    const updated: PricingGroupRow[] = [
      ...pricingData[activePricingTab],
      {
        key: `new_${Date.now()}`,
        startHour: venueStart,
        endHour: venueEnd,
        dayOfWeek: null,
        fixedPrice: 120000,
        casualPrice: 130000,
        isEditing: true,
        timeDisplay: `${formatOperatingHour(venueStart)} - ${formatOperatingHour(venueEnd)}`,
      },
    ];
    setPricingData({ ...pricingData, [activePricingTab]: updated });
  };

  const handleSavePricingGrouped = async (onSuccessNavigate?: () => void) => {
    const flatRules: UpsertPriceRuleDto[] = [];
    Object.keys(pricingData).forEach((sportType) => {
      const rows = pricingData[sportType];
      if (rows && Array.isArray(rows)) {
        rows.forEach((row) => {
          const ruleStart =
            row.startHour ||
            (venue?.operatingStartHour ? venue.operatingStartHour.substring(0, 5) : '06:00');
          const ruleEnd =
            row.endHour ||
            (venue?.operatingEndHour ? venue.operatingEndHour.substring(0, 5) : '22:00');
          const formattedStart = ruleStart.split(':').length === 2 ? `${ruleStart}:00` : ruleStart;
          const formattedEnd = ruleEnd.split(':').length === 2 ? `${ruleEnd}:00` : ruleEnd;

          flatRules.push({
            dayOfWeek: row.dayOfWeek,
            startHour: formattedStart,
            endHour: formattedEnd,
            price: row.fixedPrice || 0,
            description: 'Cố định',
            sportType,
          });
          flatRules.push({
            dayOfWeek: row.dayOfWeek,
            startHour: formattedStart,
            endHour: formattedEnd,
            price: row.casualPrice || 0,
            description: 'Vãng lai',
            sportType,
          });
        });
      }
    });

    try {
      await upsertPricesMutation.mutateAsync({ venueId, data: flatRules });
      toast.success('Đã lưu cấu hình bảng giá thành công!');
      setInitialPricingData(JSON.stringify(pricingData));
      onSuccessNavigate?.();
    } catch (error) {
      console.error(error);
      toast.error('Lỗi khi lưu cấu hình bảng giá.');
    }
  };

  const handleAddPricingType = (name: string) => {
    const trimmed = name.trim();
    if (!trimmed) return;
    if (pricingData[trimmed]) {
      toast.warning('Loại sân này đã tồn tại trong danh sách bảng giá.');
      return;
    }

    const venueStart = venue?.operatingStartHour ? venue.operatingStartHour.substring(0, 5) : '06:00';
    const venueEnd = venue?.operatingEndHour ? venue.operatingEndHour.substring(0, 5) : '22:00';

    const baseRules =
      (activePricingTab && pricingData[activePricingTab]) ||
      Object.values(pricingData)[0] || [
        {
          key: `${venueStart}_${venueEnd}_null`,
          startHour: venueStart,
          endHour: venueEnd,
          dayOfWeek: null,
          fixedPrice: 100000,
          casualPrice: 110000,
          isEditing: false,
          timeDisplay: `${formatOperatingHour(venueStart)} - ${formatOperatingHour(venueEnd)}`,
        },
      ];

    setPricingData({
      ...pricingData,
      [trimmed]: baseRules.map((item) => ({ ...item })),
    });
    setActivePricingTab(trimmed);
  };

  const handleDeletePricingType = (name: string) => {
    if (!name) return;
    if (Object.keys(pricingData).length <= 1) {
      toast.warning('Không thể xóa bảng giá duy nhất còn lại.');
      return;
    }
    setTabToDelete(name);
    setIsDeleteModalOpen(true);
  };

  const handleConfirmDeleteTab = () => {
    if (!tabToDelete) return;
    const copy = { ...pricingData };
    delete copy[tabToDelete];
    setPricingData(copy);
    setActivePricingTab(Object.keys(copy)[0] || '');
    setIsDeleteModalOpen(false);
    setTabToDelete('');
  };

  const handleRenamePricingType = (oldName: string) => {
    if (!oldName) return;
    const newName = window.prompt('Nhập tên mới cho loại sân / bảng giá:', oldName);
    if (!newName || !newName.trim() || newName.trim() === oldName) return;
    const trimmed = newName.trim();
    if (pricingData[trimmed]) {
      toast.warning('Tên loại sân này đã tồn tại.');
      return;
    }
    const copy = { ...pricingData };
    copy[trimmed] = copy[oldName];
    delete copy[oldName];
    setPricingData(copy);
    if (activePricingTab === oldName) {
      setActivePricingTab(trimmed);
    }
  };

  const hasUnsavedChanges = JSON.stringify(pricingData) !== initialPricingData;

  return {
    pricingData,
    activePricingTab,
    setActivePricingTab,
    hasUnsavedChanges,
    isAddModalOpen,
    setIsAddModalOpen,
    isDeleteModalOpen,
    setIsDeleteModalOpen,
    tabToDelete,
    setTabToDelete,
    isBackModalOpen,
    setIsBackModalOpen,
    editGroupRow,
    updateGroupRow,
    saveGroupRow,
    deleteGroupRow,
    addNewGroupRow,
    handleSavePricingGrouped,
    handleAddPricingType,
    handleDeletePricingType,
    handleConfirmDeleteTab,
    handleRenamePricingType,
  };
}
