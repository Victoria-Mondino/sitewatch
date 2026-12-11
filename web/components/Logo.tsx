export function Logo({ className = "" }: { className?: string }) {
  return (
    <span className={`inline-flex items-center gap-2 font-semibold tracking-tight ${className}`}>
      <svg width="22" height="22" viewBox="0 0 24 24" fill="none" aria-hidden>
        <rect x="1" y="1" width="22" height="22" rx="6" fill="#161920" stroke="#2A2F3A" />
        <path d="M5 13h3l2-5 3 9 2-6 1.5 2H19" stroke="#8B9DFF" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" />
      </svg>
      SiteWatch
    </span>
  );
}
