import { useState, type FormEvent } from 'react';
import { UserPlus, Pencil, KeyRound, Shield, LogOut, Power, RefreshCw } from 'lucide-react';
import { request, errorMessage, fieldError, fieldErrorsOf } from '../api';
import { useResource } from '../hooks/useResource';
import { ErrorNotice, Loading, SuccessNotice } from '../components/Feedback';
import { Modal } from '../components/Modal';
import { Pagination } from '../components/Pagination';
import { buildQuery, type PagedResult, type Role, type User } from '../types';

type Action = { kind: 'create' } | { kind: 'edit' | 'password' | 'roles' | 'status' | 'logout'; user: User };

const PAGE_SIZE = 20;

export default function Users() {
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('all');
  const [page, setPage] = useState(1);
  const [action, setAction] = useState<Action | null>(null);
  const [message, setMessage] = useState('');

  const query = buildQuery({
    page,
    pageSize: PAGE_SIZE,
    search: search.trim() || undefined,
    status: status === 'all' ? undefined : status
  });
  const users = useResource<PagedResult<User>>(`/UserManagement/users${query}`, 0, { keepPreviousData: true });
  const roles = useResource<Role[]>('/RoleManagement/roles');

  const items = users.data?.items ?? [];
  const totalCount = users.data?.totalCount ?? 0;
  const currentPage = users.data?.page ?? page;
  const hasFilters = Boolean(search.trim()) || status !== 'all';

  const openAction = (next: Action) => {
    setMessage('');
    setAction(next);
  };

  const complete = (text: string) => {
    setAction(null);
    setMessage(text);
    users.reload();
  };

  const refreshAll = () => {
    users.reload();
    roles.reload();
  };

  return (
    <div className="fade-in">
      <div className="page-header split">
        <div>
          <h1>Kullanıcılar</h1>
          <p>Hesapları, rolleri ve erişimleri yönetin.</p>
        </div>
        <button type="button" className="btn btn-primary" onClick={() => openAction({ kind: 'create' })} disabled={!roles.data}>
          <UserPlus size={18} aria-hidden="true" />Kullanıcı ekle
        </button>
      </div>
      <SuccessNotice message={message} onDismiss={() => setMessage('')} />
      <ErrorNotice message={users.error} retry={users.reload} />
      <ErrorNotice message={roles.error} retry={roles.reload} />
      <div className="toolbar">
        <label className="search-field">
          Kullanıcı ara
          <input
            className="form-control"
            type="search"
            value={search}
            placeholder="Ad, e-posta veya rol"
            onChange={e => { setSearch(e.target.value); setPage(1); }}
          />
        </label>
        <label>
          Hesap durumu
          <select className="form-control" value={status} onChange={e => { setStatus(e.target.value); setPage(1); }}>
            <option value="all">Tümü</option>
            <option value="active">Aktif</option>
            <option value="passive">Pasif</option>
          </select>
        </label>
        <button type="button" className="btn btn-outline" onClick={refreshAll} disabled={users.refreshing}>
          <RefreshCw size={17} aria-hidden="true" />
          {users.refreshing ? 'Yenileniyor…' : 'Yenile'}
        </button>
      </div>
      {users.loading ? <Loading message="Kullanıcılar yükleniyor…" /> : users.data && (
        <>
          <div className="table-container">
            <table>
              <caption className="sr-only">Kullanıcı listesi</caption>
              <thead>
                <tr>
                  <th scope="col">Ad soyad</th>
                  <th scope="col">E-posta</th>
                  <th scope="col">Roller</th>
                  <th scope="col">Durum</th>
                  <th scope="col">İşlemler</th>
                </tr>
              </thead>
              <tbody>
                {items.map(user => (
                  <tr key={user.id}>
                    <td>{user.firstName} {user.lastName}</td>
                    <td>{user.email}</td>
                    <td>
                      <div className="badges">
                        {user.roles.map(role => <span className="badge badge-primary" key={role}>{role}</span>)}
                      </div>
                    </td>
                    <td>
                      <span className={`badge badge-${user.isActive ? 'success' : 'danger'}`}>
                        {user.isActive ? 'Aktif' : 'Pasif'}
                      </span>
                    </td>
                    <td>
                      <div className="actions">
                        <button type="button" className="icon-button" title="Bilgileri düzenle" aria-label={`${user.email}: bilgileri düzenle`} onClick={() => openAction({ kind: 'edit', user })}><Pencil size={18} aria-hidden="true" /></button>
                        <button type="button" className="icon-button" title="Şifre değiştir" aria-label={`${user.email}: şifre değiştir`} onClick={() => openAction({ kind: 'password', user })}><KeyRound size={18} aria-hidden="true" /></button>
                        <button type="button" className="icon-button" title="Rolleri düzenle" aria-label={`${user.email}: rolleri düzenle`} disabled={!roles.data} onClick={() => openAction({ kind: 'roles', user })}><Shield size={18} aria-hidden="true" /></button>
                        <button type="button" className="icon-button" title={user.isActive ? 'Pasifleştir' : 'Etkinleştir'} aria-label={`${user.email}: ${user.isActive ? 'pasifleştir' : 'etkinleştir'}`} onClick={() => openAction({ kind: 'status', user })}><Power size={18} aria-hidden="true" /></button>
                        <button type="button" className="icon-button danger" title="Tüm oturumları kapat" aria-label={`${user.email}: tüm oturumları kapat`} onClick={() => openAction({ kind: 'logout', user })}><LogOut size={18} aria-hidden="true" /></button>
                      </div>
                    </td>
                  </tr>
                ))}
                {!items.length && (
                  <tr>
                    <td colSpan={5} className="empty-state">
                      {hasFilters ? 'Aramanıza uygun kullanıcı bulunamadı.' : 'Henüz kullanıcı kaydı yok.'}
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
          <Pagination page={currentPage} total={totalCount} pageSize={PAGE_SIZE} onChange={setPage} />
        </>
      )}
      {action && <UserAction action={action} roles={roles.data || []} onClose={() => setAction(null)} onComplete={complete} />}
    </div>
  );
}

function UserAction({ action, roles, onClose, onComplete }: {
  action: Action;
  roles: Role[];
  onClose: () => void;
  onComplete: (message: string) => void;
}) {
  const user = 'user' in action ? action.user : null;
  const [firstName, setFirstName] = useState(user?.firstName || '');
  const [lastName, setLastName] = useState(user?.lastName || '');
  const [email, setEmail] = useState(user?.email || '');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [selectedRoles, setSelectedRoles] = useState(user?.roles || ['Basic']);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});

  const title = {
    create: 'Kullanıcı ekle',
    edit: 'Kullanıcı bilgileri',
    password: 'Şifre değiştir',
    roles: 'Kullanıcı rolleri',
    status: user?.isActive ? 'Hesabı pasifleştir' : 'Hesabı etkinleştir',
    logout: 'Tüm oturumları kapat'
  }[action.kind];

  const firstNameError = fieldError(fieldErrors, 'firstName');
  const lastNameError = fieldError(fieldErrors, 'lastName');
  const emailError = fieldError(fieldErrors, 'email');
  const passwordError = fieldError(fieldErrors, 'password', 'newPassword');

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (busy) return;
    if ((action.kind === 'create' || action.kind === 'edit') && (!firstName.trim() || !lastName.trim())) {
      setError('Ad ve soyad alanları boş bırakılamaz.');
      return;
    }
    if ((action.kind === 'create' || action.kind === 'password') && password !== confirmPassword) {
      setError('Şifreler eşleşmiyor.');
      return;
    }
    setBusy(true);
    setError('');
    setFieldErrors({});
    const id = user?.id;
    const commands = {
      create: { endpoint: '/UserManagement/create-user', body: { firstName: firstName.trim(), lastName: lastName.trim(), email: email.trim(), password, roles: selectedRoles } },
      edit: { endpoint: '/UserManagement/update-user', body: { userId: id, firstName: firstName.trim(), lastName: lastName.trim(), email: email.trim() } },
      password: { endpoint: '/UserManagement/change-password', body: { userId: id, newPassword: password } },
      roles: { endpoint: '/UserManagement/assign-roles', body: { userId: id, roles: selectedRoles } },
      status: { endpoint: '/UserManagement/update-status', body: { userId: id, isActive: !user?.isActive } },
      logout: { endpoint: '/UserManagement/revoke-all', body: { userId: id } }
    };
    const command = commands[action.kind];
    try {
      await request(command.endpoint, { method: action.kind === 'edit' ? 'PUT' : 'POST', body: JSON.stringify(command.body) });
      onComplete(`${title}: işlem tamamlandı.`);
    } catch (e) {
      setError(errorMessage(e));
      setFieldErrors(fieldErrorsOf(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Modal title={title} busy={busy} onClose={onClose}>
      <form onSubmit={submit}>
        <ErrorNotice message={error} />
        {user && <p className="modal-description">{user.email}</p>}
        <fieldset disabled={busy}>
          {(action.kind === 'create' || action.kind === 'edit') && (
            <div className="form-grid">
              <label>
                Ad
                <input
                  className="form-control"
                  required
                  maxLength={256}
                  value={firstName}
                  onChange={e => setFirstName(e.target.value)}
                  autoComplete="given-name"
                  aria-invalid={!!firstNameError || undefined}
                />
                {firstNameError && <span className="field-error">{firstNameError}</span>}
              </label>
              <label>
                Soyad
                <input
                  className="form-control"
                  required
                  maxLength={256}
                  value={lastName}
                  onChange={e => setLastName(e.target.value)}
                  autoComplete="family-name"
                  aria-invalid={!!lastNameError || undefined}
                />
                {lastNameError && <span className="field-error">{lastNameError}</span>}
              </label>
              <label className="full-width">
                E-posta
                <input
                  className="form-control"
                  required
                  type="email"
                  maxLength={256}
                  value={email}
                  onChange={e => setEmail(e.target.value)}
                  autoComplete="off"
                  aria-invalid={!!emailError || undefined}
                />
                {emailError && <span className="field-error">{emailError}</span>}
              </label>
            </div>
          )}
          {(action.kind === 'create' || action.kind === 'password') && (
            <div className="form-grid">
              <label>
                Yeni şifre
                <input
                  className="form-control"
                  required
                  type="password"
                  minLength={12}
                  maxLength={256}
                  value={password}
                  onChange={e => setPassword(e.target.value)}
                  autoComplete="new-password"
                  aria-invalid={!!passwordError || undefined}
                />
                <small>En az 12 karakter.</small>
                {passwordError && <span className="field-error">{passwordError}</span>}
              </label>
              <label>
                Şifre tekrarı
                <input
                  className="form-control"
                  required
                  type="password"
                  minLength={12}
                  maxLength={256}
                  value={confirmPassword}
                  onChange={e => setConfirmPassword(e.target.value)}
                  autoComplete="new-password"
                />
              </label>
            </div>
          )}
          {(action.kind === 'roles' || action.kind === 'create') && (
            <fieldset className="form-group">
              <legend>Roller</legend>
              <div className="check-grid">
                {roles.map(role => (
                  <label className="check-option" key={role.id}>
                    <input
                      type="checkbox"
                      checked={selectedRoles.includes(role.name)}
                      onChange={e => setSelectedRoles(previous => e.target.checked
                        ? [...previous, role.name]
                        : previous.filter(name => name !== role.name))}
                    />
                    {role.name}
                  </label>
                ))}
              </div>
              <small>Seçim boşsa Basic rolü atanır.</small>
            </fieldset>
          )}
          {action.kind === 'status' && <p>{user?.isActive ? 'Bu hesabın erişimi durdurulacak ve açık oturumları kapatılacak.' : 'Bu hesap yeniden giriş yapabilecek.'}</p>}
          {action.kind === 'password' && <p className="muted">Şifre değiştiğinde kullanıcının açık oturumları kapatılır.</p>}
          {action.kind === 'logout' && <p>Kullanıcının bütün cihazlardaki oturumları kapatılacak. Devam etmek istiyor musunuz?</p>}
          <div className="modal-actions">
            <button type="button" className="btn btn-outline" onClick={onClose}>Vazgeç</button>
            <button className={`btn ${action.kind === 'logout' ? 'btn-danger' : 'btn-primary'}`} type="submit">
              {busy ? 'Kaydediliyor…' : action.kind === 'logout' ? 'Oturumları kapat' : 'Kaydet'}
            </button>
          </div>
        </fieldset>
      </form>
    </Modal>
  );
}
