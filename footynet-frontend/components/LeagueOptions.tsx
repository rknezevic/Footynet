import { useTranslations } from 'next-intl';
import { League } from '@/lib/lookup';

interface LeagueOptionsProps {
  leagues: League[];
}

// Renders league <option>s grouped by competition tier ("4. rang"); leagues arrive sorted by tier from the API
export default function LeagueOptions({ leagues }: LeagueOptionsProps) {
  const t = useTranslations('leagues');
  const levels = Array.from(new Set(leagues.map(l => l.level)));

  return (
    <>
      {levels.map(level => (
        <optgroup key={level} label={t('tier', { level })}>
          {leagues.filter(l => l.level === level).map(l => (
            <option key={l.id} value={l.id}>{l.name}</option>
          ))}
        </optgroup>
      ))}
    </>
  );
}
