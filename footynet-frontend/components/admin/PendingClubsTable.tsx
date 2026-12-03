'use client';

import { useState } from 'react';
import { useTranslations } from 'next-intl';
import { Check, FileText, Image as ImageIcon, X } from 'lucide-react';
import { PendingClubDto } from '@/types';
import Avatar from '@/components/Avatar';
import Button from '@/components/Button';
import { useConfirm } from '@/components/ConfirmDialog';
import { formatFileSize, openClubDocument } from '@/lib/clubDocuments';

interface PendingClubsTableProps {
  clubs: PendingClubDto[];
  actioningId: string | null;
  onApprove: (id: string) => void;
  onReject: (id: string) => void;
}

// Shared by the admin dashboard and the pending clubs page
export default function PendingClubsTable({ clubs, actioningId, onApprove, onReject }: PendingClubsTableProps) {
  const t = useTranslations('adminClubs');
  const tConfirm = useTranslations('confirm');
  const { confirm, dialog } = useConfirm();
  const [documentError, setDocumentError] = useState('');

  const openDocument = async (clubId: string, documentId: string, fileName: string) => {
    setDocumentError('');
    try {
      await openClubDocument(clubId, documentId, fileName);
    } catch {
      setDocumentError(t('openDocumentFailed'));
    }
  };

  const reject = async (club: PendingClubDto) => {
    if (await confirm({
      title: tConfirm('rejectClubTitle'),
      message: tConfirm('rejectClubText', { name: club.name }),
      confirmLabel: tConfirm('rejectClubConfirm'),
    })) onReject(club.id);
  };

  return (
    <>
    {documentError && <p className="mb-3 text-sm font-medium text-red-600" role="alert">{documentError}</p>}
    <div className="-mx-6 overflow-x-auto">
      <table className="w-full text-left text-sm">
        <thead>
          <tr className="border-b border-ink-100 text-xs uppercase tracking-wider text-ink-500">
            <th className="px-6 pb-3 font-semibold">{t('name')}</th>
            <th className="px-6 pb-3 font-semibold">{t('league')}</th>
            <th className="px-6 pb-3 font-semibold">{t('city')}</th>
            <th className="px-6 pb-3 font-semibold">{t('documents')}</th>
            <th className="px-6 pb-3 text-right font-semibold">{t('actions')}</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-ink-100">
          {clubs.map(club => (
            <tr key={club.id} className="transition-colors hover:bg-ink-50/60">
              <td className="px-6 py-3">
                <div className="flex items-center gap-3">
                  <Avatar name={club.name} size="sm" />
                  <div>
                    <p className="font-semibold text-ink-900">{club.name}</p>
                    <p className="text-xs text-ink-500">{club.email}</p>
                  </div>
                </div>
              </td>
              <td className="px-6 py-3 text-ink-600">{club.leagueName}</td>
              <td className="px-6 py-3 text-ink-600">{club.city}</td>
              <td className="px-6 py-3">
                {club.documents?.length ? (
                  <ul className="space-y-1">
                    {club.documents.map(doc => {
                      const Icon = doc.contentType.startsWith('image/') ? ImageIcon : FileText;
                      return (
                        <li key={doc.id}>
                          <button
                            type="button"
                            onClick={() => openDocument(club.id, doc.id, doc.fileName)}
                            className="inline-flex max-w-[14rem] items-center gap-1.5 text-left font-medium text-pitch-700 hover:underline"
                            title={doc.fileName}
                          >
                            <Icon className="h-3.5 w-3.5 shrink-0" />
                            <span className="truncate">{doc.fileName}</span>
                            <span className="shrink-0 text-xs font-normal text-ink-400">{formatFileSize(doc.sizeBytes)}</span>
                          </button>
                        </li>
                      );
                    })}
                  </ul>
                ) : (
                  <span className="text-xs text-ink-400">{t('noDocuments')}</span>
                )}
              </td>
              <td className="px-6 py-3">
                <div className="flex justify-end gap-2">
                  <Button size="sm" onClick={() => onApprove(club.id)} disabled={actioningId === club.id}><Check className="h-3.5 w-3.5" />{t('approve')}</Button>
                  <Button size="sm" variant="danger" onClick={() => reject(club)} disabled={actioningId === club.id}><X className="h-3.5 w-3.5" />{t('reject')}</Button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
      {dialog}
    </>
  );
}
