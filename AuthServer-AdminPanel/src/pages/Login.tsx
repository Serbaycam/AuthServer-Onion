import { useState, type FormEvent } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { ShieldCheck, Mail, Lock, LogIn } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { errorMessage, fieldError, fieldErrorsOf } from '../api';
import { ErrorNotice, Loading } from '../components/Feedback';
import './Login.css';

export default function Login() {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const auth = useAuth();
  const location = useLocation();
  const requested = (location.state as { from?: string } | null)?.from;
  const destination = requested && /^\/(dashboard|users|roles|sessions|audit)([/?#]|$)/.test(requested) ? requested : '/dashboard';

  if (auth.status === 'loading') return <main className="centered"><Loading message="Oturum kontrol ediliyor…" /></main>;
  if (auth.isAuthenticated) return <Navigate to={destination} replace />;

  const emailError = fieldError(fieldErrors, 'email');
  const passwordError = fieldError(fieldErrors, 'password');

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError('');
    setFieldErrors({});
    try {
      await auth.login(email.trim(), password);
      setPassword('');
    } catch (e) {
      setError(errorMessage(e));
      setFieldErrors(fieldErrorsOf(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="login-container">
      <div className="login-card glass-panel fade-in">
        <div className="login-header">
          <ShieldCheck size={46} className="login-logo" aria-hidden="true" />
          <h1>AuthServer</h1>
          <p>Kimlik yönetim merkezi</p>
        </div>
        <ErrorNotice
          message={auth.status === 'error' ? (auth.error || 'Oturum kontrol edilemedi.') : error}
          retry={auth.status === 'error' ? auth.retry : undefined}
        />
        <form onSubmit={submit}>
          <fieldset disabled={busy || auth.status === 'error'}>
            <div className="form-group">
              <label className="form-label" htmlFor="login-email">E-posta</label>
              <div className="input-with-icon">
                <Mail size={18} className="input-icon" aria-hidden="true" />
                <input
                  id="login-email"
                  name="email"
                  className="form-control"
                  type="email"
                  value={email}
                  onChange={e => { setEmail(e.target.value); if (error) setError(''); }}
                  autoComplete="username"
                  required
                  maxLength={256}
                  aria-invalid={!!emailError || undefined}
                  aria-describedby={emailError ? 'login-email-error' : undefined}
                />
              </div>
              {emailError && <span id="login-email-error" className="field-error">{emailError}</span>}
            </div>
            <div className="form-group">
              <label className="form-label" htmlFor="login-password">Şifre</label>
              <div className="input-with-icon">
                <Lock size={18} className="input-icon" aria-hidden="true" />
                <input
                  id="login-password"
                  name="password"
                  className="form-control"
                  type="password"
                  value={password}
                  onChange={e => { setPassword(e.target.value); if (error) setError(''); }}
                  autoComplete="current-password"
                  required
                  maxLength={256}
                  aria-invalid={!!passwordError || undefined}
                  aria-describedby={passwordError ? 'login-password-error' : undefined}
                />
              </div>
              {passwordError && <span id="login-password-error" className="field-error">{passwordError}</span>}
            </div>
            <button className="btn btn-primary login-btn" type="submit">
              {busy ? 'Giriş yapılıyor…' : <><LogIn size={19} aria-hidden="true" />Giriş yap</>}
            </button>
          </fieldset>
        </form>
        <p className="login-help">Yalnızca yetkili yöneticiler giriş yapabilir.</p>
      </div>
    </main>
  );
}
