'use client';

import { useEffect, useRef, useState } from 'react';
import { useTranslations } from 'next-intl';
import { Camera, FileText, Image as ImageIcon, Loader2, Paperclip, X } from 'lucide-react';
import { CLUB_DOCUMENT_MAX_BYTES, CLUB_DOCUMENT_MAX_FILES, formatFileSize, prepareImage } from '@/lib/clubDocuments';

// Any image (the gallery on phones offers photos, the camera too) or a PDF
const ACCEPT = 'image/*,application/pdf,.pdf';

const isPdf = (file: File) => file.type === 'application/pdf' || /\.pdf$/i.test(file.name);
const isImage = (file: File) => file.type.startsWith('image/') || /\.(jpe?g|png|webp|heic|heif)$/i.test(file.name);

// Proof that the person registering may act for the club: a photo of a signed authorisation is enough.
// Photos are made smaller in the browser; the server checks every file again by its content.
export default function ClubDocumentsPicker({ files, onChange }: { files: File[]; onChange: (files: File[]) => void }) {
  const t = useTranslations('register');
  const picker = useRef<HTMLInputElement>(null);
  const camera = useRef<HTMLInputElement>(null);
  const [problem, setProblem] = useState('');
  const [processing, setProcessing] = useState(false);
  // The camera button only makes sense on phones and tablets; on a computer it would just open a file dialog
  const [hasCamera, setHasCamera] = useState(false);

  useEffect(() => {
    setHasCamera(window.matchMedia('(pointer: coarse)').matches);
  }, []);

  const add = async (input: HTMLInputElement) => {
    const picked = Array.from(input.files ?? []);
    input.value = '';
    if (picked.length === 0) return;
    setProblem('');
    setProcessing(true);
    const next = [...files];
    try {
      for (const file of picked) {
        if (next.length >= CLUB_DOCUMENT_MAX_FILES) { setProblem(t('documentsTooMany', { max: CLUB_DOCUMENT_MAX_FILES })); break; }
        if (isPdf(file)) {
          if (file.size > CLUB_DOCUMENT_MAX_BYTES) { setProblem(t('documentsTooLarge', { name: file.name })); continue; }
          if (file.size > 0) next.push(file);
        } else if (isImage(file)) {
          const prepared = await prepareImage(file);
          if (prepared) next.push(prepared);
          else setProblem(t('documentsUnreadableImage', { name: file.name }));
        } else {
          setProblem(t('documentsBadType', { name: file.name }));
        }
      }
    } finally {
      onChange(next);
      setProcessing(false);
    }
  };

  const full = files.length >= CLUB_DOCUMENT_MAX_FILES;
  const buttonClass = 'flex flex-1 items-center justify-center gap-2 rounded-xl border-2 border-dashed border-ink-200 px-4 py-4 text-sm font-semibold text-pitch-700 transition hover:border-pitch-400 hover:bg-pitch-50/50 disabled:opacity-50';

  return (
    <fieldset>
      <legend className="field-label">{t('documentsTitle')}</legend>
      <p className="mb-3 text-xs leading-relaxed text-ink-500">{t('documentsHint', { max: CLUB_DOCUMENT_MAX_FILES })}</p>

      {files.length > 0 && (
        <ul className="mb-3 space-y-2">
          {files.map((file, i) => {
            const Icon = isPdf(file) ? FileText : ImageIcon;
            return (
              <li key={`${file.name}-${i}`} className="flex items-center gap-3 rounded-xl border border-ink-200 bg-white px-3 py-2 text-sm">
                <Icon className="h-4 w-4 shrink-0 text-pitch-700" />
                <span className="min-w-0 flex-1 truncate text-ink-900">{file.name}</span>
                <span className="shrink-0 text-xs text-ink-500">{formatFileSize(file.size)}</span>
                <button
                  type="button"
                  onClick={() => onChange(files.filter((_, j) => j !== i))}
                  className="rounded-full p-1 text-ink-500 hover:bg-ink-100 hover:text-ink-900"
                  aria-label={t('documentsRemove', { name: file.name })}
                >
                  <X className="h-4 w-4" />
                </button>
              </li>
            );
          })}
        </ul>
      )}

      {processing ? (
        <p className="flex items-center justify-center gap-2 rounded-xl border-2 border-dashed border-ink-200 px-4 py-4 text-sm text-ink-500">
          <Loader2 className="h-4 w-4 animate-spin" />{t('documentsProcessing')}
        </p>
      ) : !full && (
        <div className="flex flex-col gap-2 sm:flex-row">
          {hasCamera && (
            <button type="button" onClick={() => camera.current?.click()} className={buttonClass}>
              <Camera className="h-4 w-4" />{t('documentsTakePhoto')}
            </button>
          )}
          <button type="button" onClick={() => picker.current?.click()} className={buttonClass}>
            <Paperclip className="h-4 w-4" />{hasCamera ? t('documentsFromGallery') : t('documentsAdd')}
          </button>
        </div>
      )}
      <input ref={picker} type="file" accept={ACCEPT} multiple className="hidden" onChange={(e) => add(e.currentTarget)} />
      <input ref={camera} type="file" accept="image/*" capture="environment" className="hidden" onChange={(e) => add(e.currentTarget)} />
      {problem && <p className="mt-2 text-xs font-medium text-red-600" role="alert">{problem}</p>}
    </fieldset>
  );
}
