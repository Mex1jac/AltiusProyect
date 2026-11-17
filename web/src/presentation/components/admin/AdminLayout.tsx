import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import './AdminLayout.css';

interface AdminLayoutProps {
  children: ReactNode;
  signedIn: boolean;
  onSignOut: () => void;
}

/** Shell for the internal administration area: no public header, footer or WhatsApp widget. */
export function AdminLayout({ children, signedIn, onSignOut }: AdminLayoutProps) {
  return (
    <div className="admin-shell">
      <header className="admin-topbar">
        <Link className="admin-brand" to="/admin/cotizaciones/">
          <span className="admin-brand-name">ELEVADORES ALTIUS</span>
          <span className="admin-brand-tag">Administración</span>
        </Link>
        <nav className="admin-nav" aria-label="Navegación de administración">
          <Link to="/admin/cotizaciones/" aria-current="page">Cotizaciones</Link>
          <Link to="/">Ir al sitio</Link>
        </nav>
        {signedIn && (
          <button className="admin-signout" type="button" onClick={onSignOut}>
            <i className="fas fa-right-from-bracket" aria-hidden="true" />
            Salir
          </button>
        )}
      </header>
      <main className="admin-main">{children}</main>
    </div>
  );
}
