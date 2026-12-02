import { pageTitle } from '@/i18n/pageMetadata';

export const generateMetadata = pageTitle('adminReports');

export default function Layout({ children }: { children: React.ReactNode }) {
  return children;
}
