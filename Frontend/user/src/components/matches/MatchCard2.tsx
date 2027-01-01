import { Badge, Card, Group, Progress, Text, Avatar, Button } from '@mantine/core';
import { getDisplayCourtName } from '../../utils/match';
import { getCurrentUserId } from '../../utils/auth';
import styles from './MatchCard2.module.css';

interface MatchPlayerDto {
  userId: string;
  userName: string;
  status: string;
  isGuest?: boolean;
}

interface MatchDto {
  id: string;
  bookingId?: string | null;
  bookingStatus?: string | null;
  isVerifiedVenueBooking?: boolean;
  hostId?: string;
  title: string;
  status: string;
  startTime: string;
  endTime: string;
  venueName: string;
  courtName: string;
  venueAddress?: string | null;
  province?: string | null;
  district?: string | null;
  genderPreference?: string;
  maleFee?: number;
  femaleFee?: number;
  feeVariance?: number;
  maleSkillLevels?: string | null;
  femaleSkillLevels?: string | null;
  currentPlayers: number;
  maxPlayers: number;
  showPlayerCount?: boolean;
  isPlayerCountHidden?: boolean;
  isFull?: boolean;
  approvalMode?: string;
  detachedFromBookingReason?: string | null;
  players: MatchPlayerDto[];
  hostName: string;
}

interface MatchCard2Props {
  match: MatchDto;
  onJoin?: (matchId: string, e: React.MouseEvent) => void;
  onClick?: () => void;
  children?: React.ReactNode;
}

// Helper to format fee values (e.g., 75000 -> 75K)
const formatFeeRange = (fee?: number, variance = 0) => {
  if (fee === undefined || fee === null) return '0K';
  if (fee === 0) return 'Miễn phí';
  
  const formatK = (val: number) => {
    return `${val / 1000}K`;
  };

  if (!variance || variance === 0) {
    return formatK(fee);
  }

  const minFee = Math.max(0, fee - variance);
  const maxFee = fee;
  
  return `${formatK(minFee)} - ${formatK(maxFee)}`;
};

// Helper to format custom date/time: e.g., "19h-21h, ngày 30/6"
const formatMatchTimeCustom = (startTimeStr: string, endTimeStr: string) => {
  if (!startTimeStr || !endTimeStr) return '';
  try {
    const start = new Date(startTimeStr);
    const end = new Date(endTimeStr);
    
    if (isNaN(start.getTime()) || isNaN(end.getTime())) return '';

    const formatTime = (date: Date) => {
      const h = date.getHours();
      const m = date.getMinutes();
      return m === 0 ? `${h}h` : `${h}h${m.toString().padStart(2, '0')}`;
    };

    const startFormatted = formatTime(start);
    const endFormatted = formatTime(end);
    
    const day = start.getDate();
    const month = start.getMonth() + 1;
    
    return `${startFormatted}-${endFormatted}, ngày ${day}/${month}`;
  } catch {
    return '';
  }
};

// Helper to get initials of a name (e.g., "Trần Nguyên Phi Dương" -> "D")
const getInitials = (name: string) => {
  if (!name) return 'U';
  const parts = name.trim().split(' ');
  return parts[parts.length - 1].charAt(0).toUpperCase();
};

export default function MatchCard2({ match, onJoin, onClick, children }: MatchCard2Props) {
  const currentUserId = getCurrentUserId();
  const isHost = match.hostId && currentUserId && match.hostId.toLowerCase() === currentUserId.toLowerCase();

  // 1. Status Badge with color
  const getStatusBadge = (status: string) => {
    const normStatus = (status || '').toUpperCase();
    switch (normStatus) {
      case 'OPEN':
        return <Badge color="teal" variant="light" radius="sm">Còn chỗ</Badge>;
      case 'FULL':
        return <Badge color="orange" variant="light" radius="sm">Đầy chỗ</Badge>;
      case 'CANCELLED':
        return <Badge color="red" variant="light" radius="sm">Đã hủy</Badge>;
      case 'COMPLETED':
        return <Badge color="blue" variant="light" radius="sm">Đã xong</Badge>;
      default:
        return <Badge color="gray" variant="light" radius="sm">{status}</Badge>;
    }
  };

  // 2. Format location: e.g. "sân Huế An - Sân 1 (494, Lê Văn Việt, TP.HCM)"
  const getDisplayLocation = () => {
    const court = getDisplayCourtName(match);
    const courtSuffix = court ? ` - ${court}` : '';
    const addr = match.venueAddress || (match.district && match.province ? `${match.district}, ${match.province}` : match.province || '');
    const addrParenthesis = addr ? ` (${addr})` : '';
    return `${match.venueName}${courtSuffix}${addrParenthesis}`;
  };

  // 3. Format gender, skills, and fees
  const maleSkills = match.maleSkillLevels?.split(',').join(', ') || 'Tất cả';
  const femaleSkills = match.femaleSkillLevels?.split(',').join(', ') || 'Tất cả';

  const maleFeeRange = formatFeeRange(match.maleFee, match.feeVariance);
  const femaleFeeRange = formatFeeRange(match.femaleFee, match.feeVariance);

  const showMale = match.genderPreference !== 'FEMALE';
  const showFemale = match.genderPreference !== 'MALE';

  // 4. Progress & visibility calculation
  const isCountHidden = Boolean(match.isPlayerCountHidden) && !isHost;
  const current = match.currentPlayers || 1;
  const max = match.maxPlayers || 1;
  const percent = Math.min(100, (current / max) * 100);
  const isFullSlot = Boolean(match.isFull) || (match.status || '').toUpperCase() === 'FULL';

  const getVenueVerificationBadge = () => {
    if (match.isVerifiedVenueBooking || (match.bookingId && match.bookingStatus === 'CONFIRMED')) {
      return <Badge color="green" variant="light" size="xs" radius="sm">Sân đã xác nhận</Badge>;
    }
    if (match.bookingId && match.bookingStatus === 'PENDING') {
      return <Badge color="yellow" variant="light" size="xs" radius="sm">Chờ sân duyệt bill</Badge>;
    }
    if (match.detachedFromBookingReason) {
      return <Badge color="orange" variant="light" size="xs" radius="sm">Sân ngoài (đã tách lịch)</Badge>;
    }
    return <Badge color="gray" variant="light" size="xs" radius="sm">Sân ngoài hệ thống</Badge>;
  };

  const getApprovalModeBadge = () => {
    const mode = (match.approvalMode || 'MANUAL').toUpperCase();
    if (mode === 'AUTO_ALL') {
      return <Badge color="blue" variant="light" size="xs" radius="sm">Tự duyệt nhanh</Badge>;
    }
    if (mode === 'AUTO_CRITERIA') {
      return <Badge color="indigo" variant="light" size="xs" radius="sm">Tự duyệt tiêu chí</Badge>;
    }
    return null;
  };

  // 5. Active player avatars (Host + Approved players)
  const hostPlayer = {
    userName: match.hostName || 'Host',
    isHost: true
  };

  const approvedPlayers = (match.players || [])
    .filter((p) => p.status === 'APPROVED' || p.status === 'ATTENDED' || p.status === 'NO_SHOW')
    .map((p) => ({
      userName: p.userName,
      isHost: false
    }));

  const allActivePlayers = [hostPlayer, ...approvedPlayers];

  return (
    <Card 
      withBorder 
      padding="lg" 
      radius="md" 
      shadow="sm"
      style={{ cursor: onClick ? 'pointer' : 'default', transition: 'transform 0.2s, box-shadow 0.2s' }}
      onClick={onClick}
      onMouseEnter={(e) => {
        e.currentTarget.style.transform = 'translateY(-2px)';
        e.currentTarget.style.boxShadow = 'var(--mantine-shadow-md)';
      }}
      onMouseLeave={(e) => {
        e.currentTarget.style.transform = 'none';
        e.currentTarget.style.boxShadow = 'var(--mantine-shadow-sm)';
      }}
    >
      {/* Header Row: Status and DateTime */}
      <Group justify="space-between" align="center">
        {getStatusBadge(match.status)}
        <Text fz="xs" c="dimmed" fw={500}>
          {formatMatchTimeCustom(match.startTime, match.endTime)}
        </Text>
      </Group>

      {/* Title */}
      <Text fz="md" fw={700} mt="xs" lineClamp={2} style={{ color: 'var(--mantine-color-black)' }}>
        {match.title}
      </Text>

      {/* Verification & Approval Badges */}
      <div className={styles.badgeRow}>
        {getVenueVerificationBadge()}
        {getApprovalModeBadge()}
        {isHost && match.showPlayerCount === false && (
          <Badge color="gray" variant="outline" size="xs" radius="sm">Đang ẩn sĩ số</Badge>
        )}
      </div>

      {/* Sân & Địa chỉ */}
      <Text fz="xs" c="dimmed" mt={6} style={{ display: 'flex', alignItems: 'center', gap: 4 }}>
        📍 {getDisplayLocation()}
      </Text>

      {match.detachedFromBookingReason && (
        <div className={styles.detachedAlert}>
          Lịch sân liên kết đã bị hủy — kèo tiếp tục hoạt động như kèo sân ngoài hệ thống.
        </div>
      )}

      {/* Requirements & Fees */}
      <div style={{ marginTop: 12 }}>
        {showMale ? (
          <Text fz="xs" c="dark" style={{ lineHeight: 1.6 }}>
            🚹 <strong>Nam:</strong> {maleSkills} | <span style={{ color: 'var(--mantine-color-teal-7)' }}>{maleFeeRange}</span>
          </Text>
        ) : (
          <Text fz="xs" c="dimmed" style={{ lineHeight: 1.6 }}>
            🚹 <strong>Nam:</strong> Không tuyển
          </Text>
        )}

        {showFemale ? (
          <Text fz="xs" c="dark" style={{ marginTop: 4, lineHeight: 1.6 }}>
            🚺 <strong>Nữ:</strong> {femaleSkills} | <span style={{ color: 'var(--mantine-color-teal-7)' }}>{femaleFeeRange}</span>
          </Text>
        ) : (
          <Text fz="xs" c="dimmed" style={{ marginTop: 4, lineHeight: 1.6 }}>
            🚺 <strong>Nữ:</strong> Không tuyển
          </Text>
        )}
      </div>

      {/* Sĩ số & Progress Bar (respect ShowPlayerCount) */}
      {isCountHidden ? (
        <div className={styles.hiddenCountBox}>
          <span>Tình trạng chỗ:</span>
          <Badge color={isFullSlot ? 'orange' : 'teal'} variant="light" size="xs">
            {isFullSlot ? 'Đã đủ chỗ' : 'Còn chỗ'}
          </Badge>
        </div>
      ) : (
        <>
          <Text c="dimmed" fz="xs" mt="sm">
            Thành viên:{' '}
            <Text span fw={600} c="teal">
              {current}/{max}
            </Text>
          </Text>
          <Progress value={percent} mt={4} color="teal" size="sm" radius="xl" />
        </>
      )}

      {/* Footer Row: Avatars & Call-to-action Button */}
      <Group justify="space-between" mt="md">
        {isCountHidden ? (
          <Group gap={8}>
            <Avatar radius="xl" size="sm" alt={hostPlayer.userName} color="blue" variant="filled">
              {getInitials(hostPlayer.userName)}
            </Avatar>
            <span className={styles.hiddenNotice}>Sĩ số ẩn</span>
          </Group>
        ) : (
          <Avatar.Group spacing="sm">
            {allActivePlayers.slice(0, 3).map((player, idx) => (
              <Avatar
                key={idx}
                radius="xl"
                size="sm"
                alt={player.userName}
                color={player.isHost ? 'blue' : 'teal'}
                variant={player.isHost ? 'filled' : 'light'}
              >
                {getInitials(player.userName)}
              </Avatar>
            ))}
            {allActivePlayers.length > 3 && (
              <Avatar radius="xl" size="sm" color="gray" variant="light">
                +{allActivePlayers.length - 3}
              </Avatar>
            )}
          </Avatar.Group>
        )}

        {isHost ? (
          <Badge color="blue" variant="filled" size="sm" radius="md">Tôi là Host</Badge>
        ) : match.status === 'OPEN' ? (
          <Button
            color="teal"
            size="xs"
            radius="md"
            onClick={(e) => {
              e.stopPropagation();
              onJoin?.(match.id, e);
            }}
          >
            Tham gia
          </Button>
        ) : (
          <Button
            variant="light"
            color="gray"
            size="xs"
            radius="md"
            disabled
          >
            {match.status === 'CANCELLED' ? 'Đã hủy' : 'Đầy chỗ'}
          </Button>
        )}
      </Group>

      {children}
    </Card>
  );
}
