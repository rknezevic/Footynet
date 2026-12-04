import { ReactNode } from 'react';
import UnifiedNavBar from '@/components/UnifiedNavBar';
import ContactLine from '@/components/ContactLine';

// Common frame for logged-in pages: navbar + centred content column
export default function PageShell({ children, width = 'wide' }: { children: ReactNode; width?: 'wide' | 'narrow' | 'medium' }) {
  const max = width === 'narrow' ? 'max-w-3xl' : width === 'medium' ? 'max-w-5xl' : 'max-w-7xl';
  return (
    <div className="flex min-h-screen flex-col">
      <UnifiedNavBar />
      <main className={`mx-auto w-full ${max} flex-1 animate-fade-in-up px-4 py-8 sm:px-6 lg:px-8`}>
        {children}
      </main>
      <footer className={`mx-auto ${max} px-4 pb-8 text-center sm:px-6 lg:px-8`}>
        <ContactLine />
      </footer>
    </div>
  );
}
