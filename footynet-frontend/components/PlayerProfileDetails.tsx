'use client';

import { useLocale, useTranslations } from 'next-intl';
import { ExternalLink, Flag, Footprints, History, MapPin, Shirt } from 'lucide-react';
import { useEnumLabels } from '@/i18n/useEnumLabels';
import { PlayerProfileDto, PreferredFootType } from '@/types';
import { isHnsProfileUrl } from '@/lib/hns';
import { countryName } from '@/lib/countries';
import PositionPitch from '@/components/PositionPitch';

// Read-only player details, shared by the player's own profile and the club's applicant view
export default function PlayerProfileDetails({ profile }: { profile: PlayerProfileDto }) {
  const t = useTranslations('playerDetails');
  const labels = useEnumLabels();
  const locale = useLocale();

  const positions = profile.positions.map(p => labels.position(p));

  const facts = [
    { icon: Shirt, label: t('positions'), value: positions.length ? positions.join(' · ') : '—' },
    { icon: Footprints, label: t('preferredFoot'), value: labels.foot(profile.prefeeredFootType === PreferredFootType.Left ? 'Left' : 'Right') },
    { icon: MapPin, label: t('location'), value: [profile.city, profile.county].filter(Boolean).join(', ') || '—' },
    // Older profiles may not have it
    ...(profile.nationality ? [{ icon: Flag, label: t('nationality'), value: countryName(profile.nationality, locale) }] : []),
  ];

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-5 sm:flex-row sm:items-start">
      {profile.positions.length > 0 && <PositionPitch positions={profile.positions} size="md" legend className="mx-auto sm:mx-0" />}
      <dl className={`grid min-w-0 flex-1 grid-cols-1 gap-3 ${profile.positions.length > 0 || facts.length > 3 ? 'sm:grid-cols-2' : 'sm:grid-cols-3'}`}>
        {facts.map(({ icon: Icon, label, value }) => (
          <div key={label} className="rounded-xl bg-ink-50 p-4">
            <dt className="mb-1 flex items-center gap-1.5 text-xs font-medium text-ink-500">
              <Icon className="h-3.5 w-3.5" />{label}
            </dt>
            <dd className="text-sm font-semibold text-ink-900">{value}</dd>
          </div>
        ))}
      </dl>
      </div>

      {isHnsProfileUrl(profile.hnsProfileUrl) && (
        <a
          href={profile.hnsProfileUrl}
          target="_blank"
          rel="noopener noreferrer nofollow"
          className="inline-flex items-center gap-1.5 rounded-full border border-pitch-200 bg-pitch-50 px-3 py-1.5 text-sm font-semibold text-pitch-800 hover:bg-pitch-100"
        >
          {t('hnsProfile')}<ExternalLink className="h-3.5 w-3.5" />
        </a>
      )}

      {profile.description && (
        <div>
          <h4 className="eyebrow mb-2">{t('about')}</h4>
          <p className="whitespace-pre-line text-sm leading-relaxed text-ink-700">{profile.description}</p>
        </div>
      )}

      <div>
        <h4 className="eyebrow mb-3 flex items-center gap-1.5"><History className="h-3.5 w-3.5" />{t('career')}</h4>
        {profile.career.length === 0 ? (
          <p className="text-sm text-ink-500">{t('noCareer')}</p>
        ) : (
          <ol className="relative space-y-3 border-l-2 border-pitch-100 pl-5">
            {profile.career.map((c, i) => (
              <li key={i} className="relative">
                <span className="absolute -left-[1.6rem] top-1.5 h-2.5 w-2.5 rounded-full bg-pitch-500 ring-4 ring-white" />
                <p className="text-sm font-semibold text-ink-900">{c.clubName}</p>
                {(c.fromYear || c.toYear) && (
                  <p className="text-xs text-ink-500">
                    {c.fromYear ?? '?'} – {c.toYear ?? (c.fromYear ? t('present') : '?')}
                  </p>
                )}
              </li>
            ))}
          </ol>
        )}
      </div>
    </div>
  );
}
