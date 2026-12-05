import { useState } from 'react';
import { NavLink } from 'react-router-dom';
import { LayoutDashboard, Users, ShieldAlert, KeyRound, FileText, LogOut } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { errorMessage } from '../api';
import { formatDate } from '../types';
import { ErrorNotice } from './Feedback';
import './Sidebar.css';

const NAV_ITEMS = [
  { to: '/dashboard', label: 'Genel bakış', icon: LayoutDashboard },
  { to: '/users', label: 'Kullanıcılar', icon: Users },
  { to: '/roles', label: 'Roller ve yetkiler', icon: ShieldAlert },
  { to: '/sessions', label: 'Aktif oturumlar', icon: KeyRound },
  { to: '/audit', label: 'Denetim günlüğü', icon: FileText }
];

export default function Sidebar({ canManage }: { canManage: boolean }) {
  const { logout, user, expiresAt } = useAuth();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function signOut() {
    if (busy) return;
    setBusy(true);
    setError('');
    try { await logout(); }
    catch (e) { setError(errorMessage(e)); }
    finally { setBusy(false); }
  }

  return (
    <aside className="sidebar glass-panel">
      <a href="#main-content" className="skip-link">İçeriğe geç</a>
      <div className="sidebar-header">
        <ShieldAlert size={27} className="sidebar-icon" aria-hidden="true" />
        <span className="sidebar-brand">AuthAdmin</span>
      </div>
      {canManage && (
        <nav className="sidebar-nav" aria-label="Ana menü">
          {NAV_ITEMS.map(item => (
            <NavLink key={item.to} to={item.to} className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}>
              <item.icon size={20} aria-hidden="true" />
              <span>{item.label}</span>
            </NavLink>
          ))}
        </nav>
      )}
      <div className="sidebar-footer">
        <p className="signed-in-name">{user?.fullName}</p>
        <p className="signed-in-email">{user?.email}</p>
        {expiresAt && <p className="session-expiry">Oturum bitişi: {formatDate(expiresAt)}</p>}
        <ErrorNotice message={error} />
        <button type="button" onClick={() => { void signOut(); }} disabled={busy} className="logout-btn">
          <LogOut size={19} aria-hidden="true" />
          <span>{busy ? 'Çıkış yapılıyor…' : 'Çıkış yap'}</span>
        </button>
      </div>
    </aside>
  );
}
