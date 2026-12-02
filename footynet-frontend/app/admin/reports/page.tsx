'use client';

import { useCallback, useEffect, useState } from 'react';
import { useRouter } from 'next/navigation';
import { useFormatter, useTranslations } from 'next-intl';
import { CheckCircle2, Flag, UserX } from 'lucide-react';
import { adminService } from '@/lib/admin';
import { useEnumLabels } from '@/i18n/useEnumLabels';
import { AdminReportDto, PaginatedResult, ReportReason, ReportStatus, RoleType } from '@/types';
import PageShell from '@/components/PageShell';
import PageHeader from '@/components/PageHeader';
import Card from '@/components/Card';
import Avatar from '@/components/Avatar';
import Badge from '@/components/Badge';
import Button from '@/components/Button';
import EmptyState from '@/components/EmptyState';
import ErrorMessage from '@/components/ErrorMessage';
import Loading from '@/components/Loading';
import Pagination from '@/components/Pagination';
import { useConfirm } from '@/components/ConfirmDialog';

const PAGE_SIZE = 10;

// Reports of inappropriate behaviour sent by players and clubs
export default function AdminReports() {
  const [status, setStatus] = useState<ReportStatus>(ReportStatus.Open);
  const [data, setData] = useState<PaginatedResult<AdminReportDto> | null>(null);
  const [page, setPage] = useState(1);
  const [error, setError] = useState('');
  const [actioningId, setActioningId] = useState<string | null>(null);
  const router = useRouter();
  const t = useTranslations('adminReports');
  const tReasons = useTranslations('enums.reportReason');
  const tConfirm = useTranslations('confirm');
  const { confirm, dialog } = useConfirm();
  const labels = useEnumLabels();
  const format = useFormatter();

  const load = useCallback(async (s: ReportStatus, p: number) => {
    try {
      setError('');
      setData(await adminService.getReports(s, p, PAGE_SIZE));
    } catch (err: any) {
      const code = err?.status;
      if (code === 401 || code === 403) router.push('/login');
      else setError(t('loadFailed'));
    }
  }, [router, t]);

  useEffect(() => { load(status, page); }, [status, page, load]);

  const run = async (id: string, action: () => Promise<unknown>) => {
    setActioningId(id);
    try {
      await action();
      await load(status, page);
    } catch {
      setError(t('actionFailed'));
    } finally {
      setActioningId(null);
    }
  };

  const deactivate = async (report: AdminReportDto) => {
    if (!(await confirm({
      title: tConfirm('deactivateUserTitle'),
      message: tConfirm('deactivateUserText', { email: report.reportedEmail }),
      confirmLabel: tConfirm('deactivateUserConfirm'),
    }))) return;
    run(report.id, () => adminService.deactivateUser(report.reportedUserId));
  };

  const tabs = [
    { value: ReportStatus.Open, label: t('open') },
    { value: ReportStatus.Resolved, label: t('resolved') },
  ];

  return (
    <PageShell>
      <PageHeader title={t('title')} subtitle={t('subtitle')} />

      <div className="mb-6 inline-flex rounded-xl border border-ink-200 bg-white p-1" role="tablist">
        {tabs.map(tab => (
          <button
            key={tab.value}
            role="tab"
            aria-selected={status === tab.value}
            onClick={() => { setStatus(tab.value); setPage(1); setData(null); }}
            className={`rounded-lg px-4 py-1.5 text-sm font-medium transition ${status === tab.value ? 'bg-pitch-50 text-pitch-800' : 'text-ink-500 hover:text-ink-900'}`}
          >
            {tab.label}
          </button>
        ))}
      </div>

      {error && <div className="mb-6"><ErrorMessage message={error} /></div>}

      {data === null ? (
        <Loading />
      ) : data.items.length === 0 ? (
        <Card><EmptyState icon={Flag} title={status === ReportStatus.Open ? t('emptyOpen') : t('emptyResolved')} /></Card>
      ) : (
        <div className="space-y-4">
          {data.items.map(report => (
            <Card key={report.id}>
              <div className="flex flex-col gap-4 sm:flex-row sm:items-start">
                <Avatar name={report.reportedName} size="lg" />
                <div className="min-w-0 flex-1">
                  <div className="mb-1 flex flex-wrap items-center gap-2">
                    <h3 className="text-lg font-semibold text-ink-900">{report.reportedName}</h3>
                    <Badge>{labels.role(RoleType[report.reportedRole])}</Badge>
                    {!report.reportedIsActive && <Badge tone="gray" dot>{t('inactive')}</Badge>}
                    <Badge tone="red">{tReasons(ReportReason[report.reason])}</Badge>
                  </div>
                  <p className="mb-3 text-sm text-ink-500">
                    {report.reportedEmail} · {t('reportedBy', { name: report.reporterName, email: report.reporterEmail })} · {format.dateTime(new Date(report.createdAt), { dateStyle: 'medium', timeStyle: 'short' })}
                  </p>
                  {report.details && (
                    <blockquote className="mb-3 whitespace-pre-line rounded-xl border-l-4 border-red-200 bg-ink-50 px-4 py-3 text-sm leading-relaxed text-ink-700">
                      {report.details}
                    </blockquote>
                  )}
                </div>
                {report.status === ReportStatus.Open && (
                  <div className="flex gap-2 sm:flex-col">
                    <Button size="sm" onClick={() => run(report.id, () => adminService.resolveReport(report.id))} disabled={actioningId === report.id}>
                      <CheckCircle2 className="h-4 w-4" />{t('resolve')}
                    </Button>
                    {report.reportedIsActive && (
                      <Button variant="danger" size="sm" onClick={() => deactivate(report)} disabled={actioningId === report.id}>
                        <UserX className="h-4 w-4" />{t('deactivate')}
                      </Button>
                    )}
                  </div>
                )}
              </div>
            </Card>
          ))}
        </div>
      )}

      {data && <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />}
      {dialog}
    </PageShell>
  );
}
