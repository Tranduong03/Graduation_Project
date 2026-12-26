import { useState } from 'react';
import { Camera, Clock, Globe, Image, MapPin, Phone, Plus, Save, Trash2 } from 'lucide-react';
import { useToast } from '../../../context/ToastContext';
import {
  useAddVenueImage,
  useDeleteVenueImage,
  useUpdateVenue,
} from '../../../hooks/mutations/useOwnerMutations';
import CourtBlocksPanel from '../../../components/owner/CourtBlocksPanel';
import type { OwnerVenueDto } from '../../../types/venue';
import styles from './VenueProfileTab.module.css';

const SUPPORTED_SPORTS = ['Cầu lông', 'Quần vợt', 'Pickleball', 'Bóng đá', 'Bóng rổ', 'Khác'];

interface VenueProfileTabProps {
  venueId: string;
  venue: OwnerVenueDto;
}

export default function VenueProfileTab({ venueId, venue }: VenueProfileTabProps) {
  const { toast } = useToast();
  const updateVenueMutation = useUpdateVenue();
  const addVenueImageMutation = useAddVenueImage();
  const deleteVenueImageMutation = useDeleteVenueImage();

  const [syncedVenueId, setSyncedVenueId] = useState(venue.id);
  const [profileName, setProfileName] = useState(venue.name || '');
  const [profileAddress, setProfileAddress] = useState(venue.address || '');
  const [profilePhone, setProfilePhone] = useState(venue.contactPhone || '');
  const [profileDesc, setProfileDesc] = useState(venue.description || '');
  const [profileStart, setProfileStart] = useState(venue.operatingStartHour || '06:00');
  const [profileEnd, setProfileEnd] = useState(venue.operatingEndHour || '22:00');
  const [profileQr, setProfileQr] = useState(venue.bankQrUrl || '');
  const [profileZalo, setProfileZalo] = useState(venue.zaloContact || '');
  const [allowOnlineBooking, setAllowOnlineBooking] = useState(venue.allowOnlineBooking !== false);
  const [profileSports, setProfileSports] = useState<string[]>(venue.sportTypes || []);

  if (syncedVenueId !== venue.id) {
    setSyncedVenueId(venue.id);
    setProfileName(venue.name || '');
    setProfileAddress(venue.address || '');
    setProfilePhone(venue.contactPhone || '');
    setProfileDesc(venue.description || '');
    setProfileStart(venue.operatingStartHour || '06:00');
    setProfileEnd(venue.operatingEndHour || '22:00');
    setProfileQr(venue.bankQrUrl || '');
    setProfileZalo(venue.zaloContact || '');
    setAllowOnlineBooking(venue.allowOnlineBooking !== false);
    setProfileSports(venue.sportTypes || []);
  }

  const [newImageUrl, setNewImageUrl] = useState('');
  const [newImageType, setNewImageType] = useState<'Avatar' | 'Gallery'>('Gallery');

  const handleSportToggle = (sport: string) => {
    if (profileSports.includes(sport)) {
      setProfileSports(profileSports.filter((s) => s !== sport));
    } else {
      setProfileSports([...profileSports, sport]);
    }
  };

  const handleSaveProfile = async () => {
    if (!profileName.trim()) {
      toast.warning('Vui lòng nhập tên cơ sở!');
      return;
    }
    if (!profileAddress.trim()) {
      toast.warning('Vui lòng nhập địa chỉ!');
      return;
    }
    try {
      await updateVenueMutation.mutateAsync({
        venueId,
        data: {
          name: profileName,
          address: profileAddress,
          description: profileDesc,
          contactPhone: profilePhone,
          bankQrUrl: profileQr,
          operatingStartHour: profileStart,
          operatingEndHour: profileEnd,
          allowOnlineBooking,
          zaloContact: profileZalo,
          sportTypes: profileSports,
        },
      });
      toast.success('Cập nhật thông tin cơ sở thành công!');
    } catch (error) {
      console.error(error);
      toast.error('Lỗi cập nhật thông tin cơ sở.');
    }
  };

  const handleAddImage = async () => {
    if (!newImageUrl.trim()) return;
    try {
      await addVenueImageMutation.mutateAsync({
        venueId,
        data: {
          imageUrl: newImageUrl,
          imageType: newImageType,
        },
      });
      setNewImageUrl('');
      toast.success('Thêm hình ảnh thành công!');
    } catch (error) {
      console.error(error);
      toast.error('Lỗi thêm hình ảnh.');
    }
  };

  const handleDeleteImage = async (imageId: string) => {
    if (!window.confirm('Bạn có chắc chắn muốn xóa hình ảnh này không?')) return;
    try {
      await deleteVenueImageMutation.mutateAsync({
        venueId,
        imageId,
      });
      toast.success('Xóa hình ảnh thành công!');
    } catch (error) {
      console.error(error);
      toast.error('Lỗi xóa hình ảnh.');
    }
  };

  const avatarImages = venue.images?.filter((img) => img.imageType === 'Avatar') ?? [];
  const galleryImages =
    venue.images?.filter((img) => img.imageType === 'Gallery' || img.imageType === 'Cover') ?? [];

  return (
    <div className={`admin-section ${styles.container}`}>
      <div className={styles.card}>
        <h2 className={`admin-section-title ${styles.cardHeader}`}>
          <Globe size={20} color="#f59e0b" /> Thông tin chung cơ sở
        </h2>

        <div className={styles.formGrid}>
          <div className={styles.fullSpan}>
            <label className={styles.label}>Tên cơ sở thể thao *</label>
            <input
              type="text"
              value={profileName}
              onChange={(e) => setProfileName(e.target.value)}
              className={styles.input}
              placeholder="VD: Sân Pickleball & Badminton Premium"
            />
          </div>

          <div className={styles.fullSpan}>
            <label className={styles.label}>Địa chỉ cơ sở *</label>
            <div className={styles.inputWithIconWrapper}>
              <MapPin size={18} color="#9ca3af" className={styles.inputIcon} />
              <input
                type="text"
                value={profileAddress}
                onChange={(e) => setProfileAddress(e.target.value)}
                className={styles.inputWithIcon}
                placeholder="Số nhà, Tên đường, Quận, Thành phố..."
              />
            </div>
          </div>

          <div>
            <label className={styles.label}>Số điện thoại liên hệ *</label>
            <div className={styles.inputWithIconWrapper}>
              <Phone size={18} color="#9ca3af" className={styles.inputIcon} />
              <input
                type="text"
                value={profilePhone}
                onChange={(e) => setProfilePhone(e.target.value)}
                className={styles.inputWithIcon}
                placeholder="09xx xxx xxx"
              />
            </div>
          </div>

          <div>
            <label className={styles.label}>QR Code thanh toán (Link ảnh nhận chuyển khoản)</label>
            <input
              type="text"
              value={profileQr}
              onChange={(e) => setProfileQr(e.target.value)}
              className={styles.input}
              placeholder="URL mã QR (Ví dụ VietQR, MoMo...)"
            />
          </div>

          <div>
            <label className={styles.label}>Zalo liên hệ đặt sân trực tiếp</label>
            <input
              type="text"
              value={profileZalo}
              onChange={(e) => setProfileZalo(e.target.value)}
              className={styles.input}
              placeholder="SĐT Zalo nhận đặt sân khi tắt đặt online"
            />
          </div>

          <div className={styles.fullSpan}>
            <label className={styles.onlineToggleRow}>
              <input
                type="checkbox"
                checked={allowOnlineBooking}
                onChange={(e) => setAllowOnlineBooking(e.target.checked)}
              />
              <span>
                <strong>Cho phép khách đặt sân trực tuyến</strong> (khi tắt, khách vẫn xem được khung giờ trống nhưng chỉ liên hệ qua Zalo / SĐT)
              </span>
            </label>
          </div>

          <div>
            <label className={styles.label}>Giờ mở cửa *</label>
            <div className={styles.inputWithIconWrapper}>
              <Clock size={18} color="#9ca3af" className={styles.inputIcon} />
              <input
                type="time"
                value={profileStart}
                onChange={(e) => setProfileStart(e.target.value)}
                className={styles.inputWithIcon}
              />
            </div>
          </div>

          <div>
            <label className={styles.label}>Giờ đóng cửa *</label>
            <div className={styles.inputWithIconWrapper}>
              <Clock size={18} color="#9ca3af" className={styles.inputIcon} />
              <input
                type="time"
                value={profileEnd}
                onChange={(e) => setProfileEnd(e.target.value)}
                className={styles.inputWithIcon}
              />
            </div>
          </div>

          <div className={styles.fullSpan}>
            <label className={styles.label}>Môn thể thao kinh doanh</label>
            <div className={styles.sportChips}>
              {SUPPORTED_SPORTS.map((sport) => {
                const active = profileSports.includes(sport);
                return (
                  <button
                    key={sport}
                    type="button"
                    onClick={() => handleSportToggle(sport)}
                    className={`${styles.sportChip} ${active ? styles.sportChipActive : ''}`}
                  >
                    {sport}
                  </button>
                );
              })}
            </div>
          </div>

          <div className={styles.fullSpan}>
            <label className={styles.label}>Mô tả ngắn</label>
            <textarea
              value={profileDesc}
              onChange={(e) => setProfileDesc(e.target.value)}
              rows={4}
              className={styles.textarea}
              placeholder="Giới thiệu về cơ sở của bạn (tiện ích đi kèm, dịch vụ nước uống, bãi đỗ xe...)"
            />
          </div>
        </div>

        <div className={styles.saveRow}>
          <button
            type="button"
            onClick={handleSaveProfile}
            disabled={updateVenueMutation.isPending}
            className={styles.saveBtn}
          >
            <Save size={18} /> Lưu thông tin cơ sở
          </button>
        </div>
      </div>

      <CourtBlocksPanel venueId={venueId} />

      <div className={styles.card}>
        <h2 className={`admin-section-title ${styles.cardHeader}`}>
          <Image size={20} color="#f59e0b" /> Quản lý hình ảnh cơ sở
        </h2>

        <div className={styles.uploadBox}>
          <h3 className={styles.uploadTitle}>Thêm hình ảnh mới</h3>
          <div className={styles.uploadControls}>
            <input
              type="text"
              value={newImageUrl}
              onChange={(e) => setNewImageUrl(e.target.value)}
              placeholder="Nhập URL hình ảnh (Ví dụ: https://example.com/image.jpg)"
              className={styles.uploadInput}
            />
            <select
              value={newImageType}
              onChange={(e) => setNewImageType(e.target.value as 'Avatar' | 'Gallery')}
              className={styles.uploadSelect}
            >
              <option value="Gallery">Ảnh thư viện (Gallery)</option>
              <option value="Avatar">Ảnh Đại diện (Avatar)</option>
            </select>
            <button
              type="button"
              onClick={handleAddImage}
              disabled={addVenueImageMutation.isPending}
              className={styles.uploadBtn}
            >
              <Plus size={16} /> Thêm
            </button>
          </div>
          <p className={styles.uploadHint}>
            Gợi ý: Bạn có thể upload ảnh lên Imgur, Cloudinary rồi dán link URL vào đây.
          </p>
        </div>

        <div className={styles.imagesGrid}>
          {avatarImages.map((img) => (
            <div key={img.id} className={`${styles.imageCard} ${styles.avatarCard}`}>
              <img src={img.imageUrl} alt="Avatar" className={styles.imagePreview} />
              <div className={styles.badgeAvatar}>AVATAR</div>
              <button
                type="button"
                aria-label="Xóa ảnh đại diện"
                onClick={() => handleDeleteImage(img.id)}
                className={styles.deleteImgBtn}
              >
                <Trash2 size={14} />
              </button>
            </div>
          ))}

          {galleryImages.map((img) => (
            <div key={img.id} className={styles.imageCard}>
              <img src={img.imageUrl} alt="Gallery" className={styles.imagePreview} />
              <div className={styles.badgeGallery}>THƯ VIỆN</div>
              <button
                type="button"
                aria-label="Xóa ảnh thư viện"
                onClick={() => handleDeleteImage(img.id)}
                className={styles.deleteImgBtn}
              >
                <Trash2 size={14} />
              </button>
            </div>
          ))}

          {(!venue.images || venue.images.length === 0) && (
            <div className={styles.emptyImages}>
              <Camera size={36} className={styles.cameraIcon} />
              <p className={styles.noMargin}>
                Cơ sở chưa có hình ảnh nào. Hãy thêm ảnh Đại diện và ảnh Thư viện của sân.
              </p>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
