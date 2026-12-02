// Pojačanje logo (public/brand, made from the designer's SVG) + wordmark; "light" variant for green backgrounds
export default function Logo({ variant = 'dark', size = 'md' }: { variant?: 'dark' | 'light'; size?: 'md' | 'lg' }) {
  const text = variant === 'light' ? 'text-white' : 'text-ink-900';
  const box = size === 'lg' ? 'h-10 w-10' : 'h-8 w-8';
  return (
    <span className="inline-flex items-center gap-2.5">
      {/* eslint-disable-next-line @next/next/no-img-element -- a small static PNG; next/image adds nothing here */}
      <img src="/brand/logo-128.png" alt="" aria-hidden="true" className={`rounded-lg ${box}`} />
      <span className={`font-display font-bold tracking-tight ${size === 'lg' ? 'text-2xl' : 'text-lg'} ${text}`}>
        Poja<span className={variant === 'light' ? 'text-pitch-300' : 'text-pitch-700'}>čanje</span>
      </span>
    </span>
  );
}
