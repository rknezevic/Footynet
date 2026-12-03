export const HNS_SEMAFOR_URL = 'https://semafor.hns.family/';

// Same rule as the backend (HnsSemafor.IsProfileUrl): an https page on semafor.hns.family, not the home page
export function isHnsProfileUrl(value: string | null | undefined): value is string {
  if (!value) return false;
  try {
    const url = new URL(value.trim());
    return url.protocol === 'https:' && !url.port && !url.username
      && /^(www\.)?semafor\.hns\.family$/i.test(url.hostname)
      && url.pathname.length > 1;
  } catch {
    return false;
  }
}
