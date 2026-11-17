import { useEffect } from 'react';
import { Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { SiteContext } from './presentation/siteContext';
import { SiteService } from './application/services/siteService';
import { StaticContentRepository } from './infrastructure/staticContentRepository';
import { Header } from './presentation/components/Header';
import { Footer } from './presentation/components/Footer';
import { WhatsAppWidget } from './presentation/components/WhatsAppWidget';
import { HomePage } from './presentation/pages/HomePage';
import { AboutPage } from './presentation/pages/AboutPage';
import { ProductsPage } from './presentation/pages/ProductsPage';
import { ProjectsPage } from './presentation/pages/ProjectsPage';
import { ContactPage } from './presentation/pages/ContactPage';
import { QuoteRequestPage } from './presentation/pages/QuoteRequestPage';
import { AdminQuotesPage } from './presentation/pages/AdminQuotesPage';

// Composition root: static repository -> application service -> context.
const siteService = new SiteService(new StaticContentRepository());

const pageTitles: Record<string, string> = {
  '/': 'Inicio - Elevadores Altius',
  '/quienes-somos/': 'Quienes Somos - Elevadores Altius',
  '/productos/': 'Productos - Elevadores Altius',
  '/cotizaciones/': 'Cotizaciones - Elevadores Altius',
  '/proyectos-especiales-en-america-latina/': 'Proyectos - Elevadores Altius',
  '/contacto/': 'Contacto - Elevadores Altius',
  '/admin/': 'Cotizaciones (administración) - Elevadores Altius',
  '/admin/cotizaciones/': 'Cotizaciones (administración) - Elevadores Altius',
};

/** Scrolls to the top and updates the document title on every route change. */
function ScrollToTop() {
  const { pathname } = useLocation();

  useEffect(() => {
    window.scrollTo({ top: 0, left: 0, behavior: 'auto' });
    const normalized = pathname === '/' ? '/' : `${pathname.replace(/\/+$/, '')}/`;
    document.title = pageTitles[normalized] ?? 'Elevadores Altius';
  }, [pathname]);

  return null;
}

/** Public marketing site: shared header, footer and WhatsApp widget. */
function PublicSite() {
  return (
    <>
      <Header />
      <main>
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/quienes-somos/" element={<AboutPage />} />
          <Route path="/productos/" element={<ProductsPage />} />
          <Route path="/cotizaciones/" element={<QuoteRequestPage />} />
          <Route
            path="/proyectos-especiales-en-america-latina/"
            element={<ProjectsPage />}
          />
          <Route path="/contacto/" element={<ContactPage />} />
          <Route path="*" element={<HomePage />} />
        </Routes>
      </main>
      <Footer />
      <WhatsAppWidget />
    </>
  );
}

/** Internal administration area: no public header, footer or WhatsApp widget. */
function AdminArea() {
  return (
    <Routes>
      <Route index element={<Navigate to="cotizaciones/" replace />} />
      <Route path="cotizaciones/" element={<AdminQuotesPage />} />
      <Route path="*" element={<Navigate to="cotizaciones/" replace />} />
    </Routes>
  );
}

export default function App() {
  return (
    <SiteContext.Provider value={siteService}>
      <ScrollToTop />
      <Routes>
        <Route path="/admin/*" element={<AdminArea />} />
        <Route path="*" element={<PublicSite />} />
      </Routes>
    </SiteContext.Provider>
  );
}
