export function CourtLinesPattern() {
  return (
    <svg
      className="court-lines-svg"
      xmlns="http://www.w3.org/2000/svg"
      viewBox="0 0 1340 610"
      preserveAspectRatio="none"
    >
      <defs>
        <linearGradient id="badmintonCourtGrad" x1="0%" y1="0%" x2="100%" y2="100%">
          <stop offset="0%" stopColor="#064e3b" />
          <stop offset="50%" stopColor="#007028" />
          <stop offset="100%" stopColor="#39ec7e" />
        </linearGradient>
      </defs>
      <rect width="1340" height="610" fill="url(#badmintonCourtGrad)" />
      <g stroke="rgba(255,255,255,0.4)" strokeWidth="4" fill="none">
        <rect x="0" y="0" width="1340" height="610" strokeWidth="6" />
        <line x1="670" y1="0" x2="670" y2="610" strokeWidth="8" stroke="rgba(255,255,255,0.6)" />
        <line x1="472" y1="0" x2="472" y2="610" />
        <line x1="868" y1="0" x2="868" y2="610" />
        <line x1="76" y1="0" x2="76" y2="610" />
        <line x1="1264" y1="0" x2="1264" y2="610" />
        <line x1="0" y1="46" x2="1340" y2="46" />
        <line x1="0" y1="564" x2="1340" y2="564" />
        <line x1="0" y1="305" x2="472" y2="305" />
        <line x1="868" y1="305" x2="1340" y2="305" />
      </g>
    </svg>
  );
}

export function BrandLogo() {
  return (
    <div className="brand-logo-container">
      <svg className="brand-logo-icon" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg">
        <rect x="3" y="3" width="18" height="18" rx="2" stroke="currentColor" strokeWidth="1.8" />
        <line x1="3" y1="12" x2="21" y2="12" stroke="currentColor" strokeWidth="1.8" />
        <circle cx="12" cy="12" r="4" stroke="currentColor" strokeWidth="1.8" />
      </svg>
      <span className="brand-logo-text">SPORTCONNECT</span>
    </div>
  );
}
