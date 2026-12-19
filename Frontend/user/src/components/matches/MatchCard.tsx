import { Users, MapPin, Calendar, CircleDollarSign, Award } from 'lucide-react';
import { formatMatchTime } from '../../utils/time';
import { getDisplayCourtName } from '../../utils/match';
import type { MatchDto } from '../../types/match';

interface MatchCardProps {
  match: MatchDto;
  onJoin: (matchId: string, e: React.MouseEvent) => void;
  onClick: () => void;
}

export default function MatchCard({ match, onJoin, onClick }: MatchCardProps) {
  const { dateStr, timeStr } = formatMatchTime(match.startTime, match.endTime, false, true);

  return (
    <div className="match-card" onClick={onClick}>
      <div>
        {/* Badge and Level */}
        <div className="match-card-header">
          <span className={`match-card-status ${match.status.toLowerCase()}`}>
            {match.status === 'OPEN' ? 'ĐANG TUYỂN' : match.status === 'CANCELLED' ? 'ĐÃ HỦY' : 'ĐÃ ĐỦ'}
          </span>
          <span className="match-card-level">
            <Award size={14} />
            Trình độ: <strong>{match.skillLevel}</strong>
          </span>
        </div>

        <h3 className="match-card-title">{match.title}</h3>

        {/* Venue & Court */}
        <div className="match-card-info-row">
          <MapPin size={16} className="match-card-info-icon" />
          <span>{match.venueName} ({getDisplayCourtName(match)})</span>
        </div>

        {/* Time */}
        <div className="match-card-info-row">
          <Calendar size={16} className="match-card-info-icon" />
          <span>{dateStr} | <strong>{timeStr}</strong></span>
        </div>
      </div>

      {/* Footer Stats & Call to Action */}
      <div className="match-card-footer">
        <div>
          <div className="match-card-stat-label">
            <Users size={14} />
            Thành viên:
          </div>
          <div className="match-card-stat-val">
            {match.currentPlayers} / {match.maxPlayers}
          </div>
        </div>

        <div>
          <div className="match-card-stat-label">
            <CircleDollarSign size={14} />
            Phí/người:
          </div>
          <div className="match-card-stat-val">
            {match.feePerPlayer === 0 ? 'Miễn phí' : `${match.feePerPlayer.toLocaleString('vi-VN')}đ`}
          </div>
        </div>

        {match.status === 'OPEN' ? (
          <button
            onClick={(e) => {
              e.stopPropagation();
              onJoin(match.id, e);
            }}
            className="match-card-action-btn"
          >
            Tham gia
          </button>
        ) : (
          <button 
            disabled 
            className="match-card-action-btn" 
            style={{ backgroundColor: '#f1f5f9', color: '#94a3b8', cursor: 'not-allowed' }}
          >
            {match.status === 'CANCELLED' ? 'Đã hủy' : 'Đầy chỗ'}
          </button>
        )}
      </div>
    </div>
  );
}
