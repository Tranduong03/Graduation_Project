import { getCurrentUserId } from './auth';

export function getDisplayCourtName(match: { courtName?: string | null; hostId?: string | null }): string {
  const rawCourt = match.courtName || '';
  if (!rawCourt.startsWith('[HIDDEN]')) {
    return rawCourt;
  }

  const currentUserId = getCurrentUserId();
  const isHost = currentUserId === match.hostId;

  if (isHost) {
    return rawCourt.replace('[HIDDEN]', '');
  }

  return '•••••• (Thông tin ẩn)';
}
