'use client';

import { useTranslations } from 'next-intl';
import { OPERATOR } from '@/components/legal/content';

// A quiet line with the contact address, for suggestions and problems with the app
export default function ContactLine({ tone = 'light', className = '' }: { tone?: 'light' | 'dark'; className?: string }) {
  const t = useTranslations('contact');
  const colors = tone === 'dark'
    ? 'text-white/60 [&_a]:text-white/85 [&_a:hover]:text-white'
    : 'text-ink-400 [&_a]:text-ink-600 [&_a:hover]:text-pitch-700';

  return (
    <p className={`text-xs ${colors} ${className}`}>
      {t('prompt')}{' '}
      <a href={`mailto:${OPERATOR.email}`} className="whitespace-nowrap underline decoration-current/30 underline-offset-2 transition-colors">
        {OPERATOR.email}
      </a>
    </p>
  );
}
