'use client';

import { useTranslations } from 'next-intl';
import { useEnumLabels } from '@/i18n/useEnumLabels';
import { PositionType } from '@/types';

// A tactics board: a pitch seen from above (attacking upwards) with the eleven spots of a 4-3-3, and the
// positions in question highlighted. The first highlighted position is the main one (gold ring).

// Pitch is 68 x 105 (metres, so the markings have real proportions)
const W = 68;
const H = 105;

// Two circles for centre-back, so the board shows a full team of eleven
const SPOTS: { position: PositionType; x: number; y: number }[] = [
  { position: PositionType.Striker, x: 34, y: 15 },
  { position: PositionType.LeftWinger, x: 11, y: 23 },
  { position: PositionType.RightWinger, x: 57, y: 23 },
  { position: PositionType.AttackingMidfielder, x: 34, y: 33 },
  { position: PositionType.CentralMidfielder, x: 34, y: 48 },
  { position: PositionType.DefensiveMidfielder, x: 34, y: 62 },
  { position: PositionType.LeftBack, x: 10, y: 74 },
  { position: PositionType.CenterBack, x: 25, y: 81 },
  { position: PositionType.CenterBack, x: 43, y: 81 },
  { position: PositionType.RightBack, x: 58, y: 74 },
  { position: PositionType.Goalkeeper, x: 34, y: 97 },
];

// The usual abbreviations, the same in both languages (full names are in the tooltip and the label)
const SHORT: Record<PositionType, string> = {
  [PositionType.Goalkeeper]: 'GK',
  [PositionType.RightBack]: 'RB',
  [PositionType.CenterBack]: 'CB',
  [PositionType.LeftBack]: 'LB',
  [PositionType.DefensiveMidfielder]: 'DM',
  [PositionType.CentralMidfielder]: 'CM',
  [PositionType.AttackingMidfielder]: 'AM',
  [PositionType.RightWinger]: 'RW',
  [PositionType.LeftWinger]: 'LW',
  [PositionType.Striker]: 'ST',
};

const SIZES = {
  // Card thumbnails: no letters, just the dots
  xs: 'w-14',
  sm: 'w-24',
  md: 'w-40',
  lg: 'w-52',
  // As wide as its container (meant for the horizontal board)
  full: 'w-full',
};

// Accepts the API's enum names ("LeftBack") as well as numbers
export function toPositionType(value: string | number | null | undefined): PositionType | null {
  if (value == null || value === '') return null;
  if (typeof value === 'number') return value in PositionType ? value : null;
  const parsed = PositionType[value as keyof typeof PositionType];
  return parsed === undefined ? null : parsed;
}

interface PositionPitchProps {
  // In order of importance; the first one is the main position
  positions: (PositionType | string | number | null | undefined)[];
  size?: keyof typeof SIZES;
  // Explains the gold ring when there are several positions
  legend?: boolean;
  // Horizontal: lying on its side, attacking to the right (fills a wide card)
  orientation?: 'vertical' | 'horizontal';
  className?: string;
}

// Fixed colours (Tailwind emerald 900/800, amber 400). The board is drawn as an image rather than inline
// SVG: dark-mode browser extensions (e.g. Dark Reader) recolour inline SVG, which washed the grass out, but
// leave images alone, so the board looks the same for everyone.
const GRASS = '#064e3b';
const STRIPE = '#065f46';
const GOLD = '#fbbf24';

function boardSvg(selected: PositionType[], showLetters: boolean, horizontal: boolean): string {
  const main = selected[0];
  // Drawn upright, then turned a quarter to the right; letters are turned back so they stay readable
  const turn = horizontal ? ` transform="translate(${H} 0) rotate(90)"` : '';
  const viewBox = horizontal ? `-2 -2 ${H + 4} ${W + 4}` : `-2 -2 ${W + 4} ${H + 4}`;

  const stripes = Array.from({ length: 7 }, (_, i) => `<rect x="0" y="${i * 15}" width="${W}" height="7.5" fill="${STRIPE}"/>`).join('');
  // An array joined at run time rather than templates added with "+": the production minifier folds the
  // constant numbers into such a sum and dropped the text after them ('height="105<line'), which broke the image
  const markings = [
    `<g fill="none" stroke="#fff" stroke-opacity=".55" stroke-width=".6">`,
    `<rect x="0" y="0" width="${W}" height="${H}"/>`,
    `<line x1="0" y1="${H / 2}" x2="${W}" y2="${H / 2}"/>`,
    `<circle cx="${W / 2}" cy="${H / 2}" r="9.15"/>`,
    `<rect x="13.85" y="0" width="40.3" height="16.5"/><rect x="24.85" y="0" width="18.3" height="5.5"/>`,
    `<rect x="13.85" y="${H - 16.5}" width="40.3" height="16.5"/><rect x="24.85" y="${H - 5.5}" width="18.3" height="5.5"/>`,
    `<path d="M ${W / 2 - 7.3} 16.5 A 9.15 9.15 0 0 0 ${W / 2 + 7.3} 16.5"/>`,
    `<path d="M ${W / 2 - 7.3} ${H - 16.5} A 9.15 9.15 0 0 1 ${W / 2 + 7.3} ${H - 16.5}"/>`,
    `</g><g fill="#fff" fill-opacity=".55"><circle cx="${W / 2}" cy="${H / 2}" r=".7"/><circle cx="${W / 2}" cy="11" r=".6"/><circle cx="${W / 2}" cy="${H - 11}" r=".6"/></g>`,
  ].join('');

  const players = SPOTS.map(({ position, x, y }) => {
    const active = selected.includes(position);
    const r = active ? 5.2 : 3.6;
    const ring = active && position === main && selected.length > 1
      ? `<circle cx="${x}" cy="${y}" r="${r + 1.8}" fill="none" stroke="${GOLD}" stroke-width="1.2"/>` : '';
    const dot = active
      ? `<circle cx="${x}" cy="${y}" r="${r}" fill="#fff" stroke="#fff" stroke-width=".8"/>`
      : `<circle cx="${x}" cy="${y}" r="${r}" fill="#fff" fill-opacity=".1" stroke="#fff" stroke-opacity=".45" stroke-width=".5"/>`;
    const letters = showLetters
      ? `<text x="${x}" y="${y}"${horizontal ? ` transform="rotate(-90 ${x} ${y})"` : ''} text-anchor="middle" dominant-baseline="central" ` +
        `font-family="Arial, Helvetica, sans-serif" font-weight="700" font-size="${active ? 3.8 : 2.6}" ` +
        (active ? `fill="${GRASS}"` : `fill="#fff" fill-opacity=".6"`) + `>${SHORT[position]}</text>`
      : '';
    return `<g>${ring}${dot}${letters}</g>`;
  }).join('');

  // No animation: browsers may show an image's first frame only, which would hide the highlighted players
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${viewBox}"><g${turn}>` +
    `<rect x="-2" y="-2" width="${W + 4}" height="${H + 4}" rx="3" fill="${GRASS}"/>${stripes}${markings}${players}</g></svg>`;
}

export default function PositionPitch({ positions, size = 'md', legend = false, orientation = 'vertical', className = '' }: PositionPitchProps) {
  const t = useTranslations('positionPitch');
  const labels = useEnumLabels();
  const selected = positions.map(toPositionType).filter((p): p is PositionType => p !== null);
  const names = selected.map(p => labels.position(p));
  const horizontal = orientation === 'horizontal';
  const src = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(boardSvg(selected, size !== 'xs', horizontal))}`;
  const description = names.length ? t('label', { positions: names.join(', ') }) : t('empty');

  return (
    <figure className={`shrink-0 ${SIZES[size]} ${className}`}>
      {/* eslint-disable-next-line @next/next/no-img-element -- generated inline image, nothing to optimise */}
      <img
        src={src}
        alt={description}
        title={names.join(', ') || undefined}
        className={`block h-auto w-full rounded-lg shadow-card ${horizontal ? 'aspect-[109/72]' : 'aspect-[72/109]'}`}
        draggable={false}
      />
      {legend && selected.length > 1 && (
        <figcaption className="mt-2 flex items-center gap-1.5 whitespace-nowrap text-[11px] text-ink-500">
          <span className="h-2.5 w-2.5 rounded-full border-2 border-amber-400" />{t('main')}
        </figcaption>
      )}
    </figure>
  );
}
