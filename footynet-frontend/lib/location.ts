import { api } from './api';

export interface LocationSuggestion {
  name: string;
  mapboxId: string;
  region?: string;
}

// A random UUID v4. crypto.randomUUID() exists only on HTTPS and localhost, so it fails when the dev
// server is opened by its network address (e.g. from a phone); getRandomValues works everywhere.
function newSessionToken() {
  const b = crypto.getRandomValues(new Uint8Array(16));
  b[6] = (b[6] & 0x0f) | 0x40;
  b[8] = (b[8] & 0x3f) | 0x80;
  const hex = Array.from(b, x => x.toString(16).padStart(2, '0')).join('');
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`;
}

// Mapbox bills a search per session: the same token for every suggestion until a place is picked
let sessionToken = newSessionToken();

export const locationService = {
  async suggest(query: string): Promise<LocationSuggestion[]> {
    if (!query || query.length < 2) return [];
    const response = await api.get('/Location/suggest', {
      params: { q: query, sessionToken },
    });
    const data = response.data;
    return (data.suggestions || [])
      .filter((s: any) => s.feature_type === 'place')
      .map((s: any) => ({
        name: s.name,
        mapboxId: s.mapbox_id,
        region: s.context?.region?.name || '',
      }));
  },

  async retrieve(mapboxId: string): Promise<{ name: string; region: string }> {
    const response = await api.get(`/Location/retrieve/${mapboxId}`, {
      params: { sessionToken },
    });
    sessionToken = newSessionToken();
    const feature = response.data.features?.[0];
    return {
      name: feature?.properties?.name || '',
      region: feature?.properties?.context?.region?.name || '',
    };
  },
};
