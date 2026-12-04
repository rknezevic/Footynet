'use client';

import { useMemo } from 'react';
import { useLocale, useTranslations } from 'next-intl';
import FormSelect from '@/components/FormSelect';
import { countryName, otherCountries, POPULAR_NATIONALITIES } from '@/lib/countries';

// Country picker: the most common nationalities first, then every other country by name
export default function NationalitySelect({ value, onChange }: { value: string; onChange: (code: string) => void }) {
  const t = useTranslations('nationality');
  const locale = useLocale();
  const others = useMemo(() => otherCountries(locale), [locale]);

  return (
    <FormSelect id="nationality" label={t('label')} value={value} onChange={(e) => onChange(e.target.value)} required>
      <optgroup label={t('popular')}>
        {POPULAR_NATIONALITIES.map(code => <option key={code} value={code}>{countryName(code, locale)}</option>)}
      </optgroup>
      <optgroup label={t('all')}>
        {others.map(c => <option key={c.code} value={c.code}>{c.name}</option>)}
      </optgroup>
    </FormSelect>
  );
}
