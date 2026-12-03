import { api } from '@/lib/api';
import { RegisterDocumentDto } from '@/types';

// Same limits as the backend (ClubDocumentRules)
export const CLUB_DOCUMENT_MAX_FILES = 3;
export const CLUB_DOCUMENT_MAX_BYTES = 4 * 1024 * 1024;

const KEEP_AS_IS = ['image/jpeg', 'image/png', 'image/webp'];
const SMALL_ENOUGH = 1.5 * 1024 * 1024;

// Phone photos are often 3-10 MB (and HEIC on iPhones): they are scaled down and saved as JPEG in the
// browser, which keeps a document readable at a fraction of the size. Returns null when the browser
// can't read the image.
export async function prepareImage(file: File): Promise<File | null> {
  if (KEEP_AS_IS.includes(file.type) && file.size <= SMALL_ENOUGH) return file;

  let bitmap: ImageBitmap;
  try {
    bitmap = await createImageBitmap(file, { imageOrientation: 'from-image' });
  } catch {
    return KEEP_AS_IS.includes(file.type) && file.size <= CLUB_DOCUMENT_MAX_BYTES ? file : null;
  }

  const baseName = file.name.replace(/\.[^.]*$/, '') || 'fotografija';
  try {
    for (const [maxSide, quality] of [[2400, 0.85], [1800, 0.75], [1400, 0.7]] as const) {
      const scale = Math.min(1, maxSide / Math.max(bitmap.width, bitmap.height));
      const canvas = document.createElement('canvas');
      canvas.width = Math.round(bitmap.width * scale);
      canvas.height = Math.round(bitmap.height * scale);
      const ctx = canvas.getContext('2d')!;
      // White behind transparent PNGs, which JPEG can't keep
      ctx.fillStyle = '#fff';
      ctx.fillRect(0, 0, canvas.width, canvas.height);
      ctx.imageSmoothingQuality = 'high';
      ctx.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
      const blob = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/jpeg', quality));
      if (blob && blob.size <= CLUB_DOCUMENT_MAX_BYTES) {
        return new File([blob], `${baseName}.jpg`, { type: 'image/jpeg' });
      }
    }
    return null;
  } finally {
    bitmap.close();
  }
}

export function formatFileSize(bytes: number): string {
  if (bytes < 1024 * 1024) return `${Math.max(1, Math.round(bytes / 1024))} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

// The register request is JSON, so files travel as base64 strings
export function toRegisterDocument(file: File): Promise<RegisterDocumentDto> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      const dataUrl = String(reader.result);
      resolve({ fileName: file.name, data: dataUrl.slice(dataUrl.indexOf(',') + 1) });
    };
    reader.onerror = () => reject(reader.error);
    reader.readAsDataURL(file);
  });
}

// Admin only. Opens the file in a new tab; the tab is opened right away (inside the click) so the
// browser doesn't block it as a pop-up, and gets the file once it has been downloaded with the admin's token.
// If pop-ups are blocked anyway, the file is saved as a download instead (the admin page stays open).
export async function openClubDocument(clubId: string, documentId: string, fileName: string): Promise<void> {
  const tab = window.open('', '_blank');
  try {
    const res = await api.get<Blob>(`/Admin/clubs/${clubId}/documents/${documentId}`, { responseType: 'blob' });
    const url = URL.createObjectURL(res.data);
    if (tab) {
      tab.location.href = url;
    } else {
      const link = document.createElement('a');
      link.href = url;
      link.download = fileName;
      link.click();
    }
    // Long enough for the new tab to load it
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
  } catch (err) {
    tab?.close();
    throw err;
  }
}
