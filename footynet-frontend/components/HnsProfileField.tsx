'use client';

import { useTranslations } from 'next-intl';
import { ExternalLink } from 'lucide-react';
import { HNS_SEMAFOR_URL } from '@/lib/hns';

// Optional link to the player's profile on HNS Semafor, with a link to the site to look it up
export default function HnsProfileField({ value, onChange }: { value: string; onChange: (v: string) => void }) {
  const t = useTranslations('hns');

  return (
    <div>
      <label htmlFor="hns-profile-url" className="field-label">{t('label')}</label>
      <input
        id="hns-profile-url"
        type="url"
        inputMode="url"
        value={value}
        onChange={(e) => onChange(e.target.value)}
        placeholder="https://semafor.hns.family/..."
        pattern="https://(www\.)?semafor\.hns\.family/.+"
        title={t('invalid')}
        maxLength={300}
        className="field"
      />
      <p className="mt-1 text-xs text-ink-500">{t('hint')}</p>
      <a
        href={HNS_SEMAFOR_URL}
        target="_blank"
        rel="noopener noreferrer"
        className="mt-1.5 inline-flex items-center gap-1 text-sm font-semibold text-pitch-700 hover:underline"
      >
        {t('open')}<ExternalLink className="h-3.5 w-3.5" />
      </a>
    </div>
  );
}
