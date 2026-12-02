'use client';

import { useState } from 'react';
import { useTranslations } from 'next-intl';
import { CheckCircle2, Flag } from 'lucide-react';
import { reportService } from '@/lib/reports';
import { ReportReason } from '@/types';
import Button from '@/components/Button';
import ErrorMessage from '@/components/ErrorMessage';
import Modal from '@/components/Modal';

const REASONS = [ReportReason.Harassment, ReportReason.Spam, ReportReason.FakeProfile, ReportReason.InappropriateContent, ReportReason.Other];

// "Report" button + form; used in a conversation, on an applicant's profile and on a club's job ad
export default function ReportUserButton({ userId, name }: { userId: string; name: string }) {
  const t = useTranslations('reportUser');
  const tReasons = useTranslations('enums.reportReason');
  const tCommon = useTranslations('common');
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState<ReportReason | null>(null);
  const [details, setDetails] = useState('');
  const [sending, setSending] = useState(false);
  const [sent, setSent] = useState(false);
  const [error, setError] = useState('');

  const close = () => { setOpen(false); setReason(null); setDetails(''); setSent(false); setError(''); };
  const detailsRequired = reason === ReportReason.Other;

  // The send button is in the modal's footer, outside the form, so it calls this directly
  const submit = async (e?: React.FormEvent) => {
    e?.preventDefault();
    if (reason === null) return;
    setSending(true);
    setError('');
    try {
      await reportService.create({ reportedUserId: userId, reason, details: details.trim() || undefined });
      setSent(true);
    } catch (err: any) {
      setError(err?.message || t('failed'));
    } finally {
      setSending(false);
    }
  };

  return (
    <>
      <Button variant="ghost" size="sm" onClick={() => setOpen(true)}>
        <Flag className="h-3.5 w-3.5" />{t('button')}
      </Button>

      {open && (
        <Modal
          title={t('title')}
          onClose={close}
          footer={sent ? (
            <Button variant="secondary" onClick={close}>{tCommon('close')}</Button>
          ) : (
            <>
              <Button variant="secondary" onClick={close}>{tCommon('cancel')}</Button>
              <Button variant="danger" onClick={() => submit()} disabled={reason === null || sending || (detailsRequired && !details.trim())}>
                {sending ? t('sending') : t('submit')}
              </Button>
            </>
          )}
        >
          {sent ? (
            <div className="flex flex-col items-center py-4 text-center">
              <CheckCircle2 className="mb-3 h-12 w-12 text-pitch-500" />
              <p className="font-semibold text-ink-900">{t('sentTitle')}</p>
              <p className="mt-1 text-sm text-ink-500">{t('sentText')}</p>
            </div>
          ) : (
            <form onSubmit={submit} className="space-y-4">
              <p className="text-sm leading-relaxed text-ink-600">{t('intro', { name })}</p>
              {error && <ErrorMessage message={error} />}
              <fieldset>
                <legend className="field-label">{t('reason')}</legend>
                <div className="space-y-2">
                  {REASONS.map(r => (
                    <label key={r} className={`flex cursor-pointer items-center gap-3 rounded-xl border px-4 py-3 text-sm transition ${
                      reason === r ? 'border-pitch-600 bg-pitch-50 text-pitch-800' : 'border-ink-200 text-ink-700 hover:border-ink-300'
                    }`}>
                      <input type="radio" name="report-reason" className="accent-pitch-700" checked={reason === r} onChange={() => setReason(r)} />
                      {tReasons(ReportReason[r])}
                    </label>
                  ))}
                </div>
              </fieldset>
              <div>
                <label className="field-label" htmlFor="report-details">{detailsRequired ? t('detailsRequired') : t('details')}</label>
                <textarea
                  id="report-details"
                  className="field min-h-[6rem]"
                  maxLength={1000}
                  value={details}
                  onChange={e => setDetails(e.target.value)}
                  placeholder={t('detailsPlaceholder')}
                  required={detailsRequired}
                />
              </div>
            </form>
          )}
        </Modal>
      )}
    </>
  );
}
