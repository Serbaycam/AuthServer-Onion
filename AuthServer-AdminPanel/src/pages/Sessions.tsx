import { useState } from 'react';
import { RefreshCw, ShieldBan } from 'lucide-react';
import { request, errorMessage } from '../api';
import { useResource } from '../hooks/useResource';
import { ErrorNotice, Loading, SuccessNotice } from '../components/Feedback';
import { Modal } from '../components/Modal';
import { Pagination } from '../components/Pagination';
import { buildQuery, formatDate, type ActiveSession, type PagedResult } from '../types';

const PAGE_SIZE = 20;

export default function Sessions() {
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [target, setTarget] = useState<ActiveSession | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const query = buildQuery({
    page,
    pageSize: PAGE_SIZE,
    search: search.trim() || undefined
  });
  const sessions = useResource<PagedResult<ActiveSession>>(`/SessionManagement/sessions${query}`, 30000, { keepPreviousData: true });

  const items = sessions.data?.items ?? [];
  const totalCount = sessions.data?.totalCount ?? 0;
  const currentPage = sessions.data?.page ?? page;
  const hasSearch = Boolean(search.trim());

  async function kill() {
    if (!target || busy) return;
    setBusy(true);
    setError('');
    try {
      await request('/SessionManagement/kill-session', { method: 'POST', body: JSON.stringify({ tokenId: target.tokenId }) });
      setTarget(null);
      setMessage('Oturum kapatıldı.');
      sessions.reload();
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="fade-in">
      <div className="page-header split">
        <div>
          <h1>Aktif oturumlar</h1>
          <p>Liste 30 saniyede bir yenilenir.</p>
        </div>
        <button type="button" className="btn btn-outline" onClick={sessions.reload} disabled={sessions.refreshing}>
          <RefreshCw size={17} aria-hidden="true" />
          {sessions.refreshing ? 'Yenileniyor…' : 'Yenile'}
        </button>
      </div>
      <SuccessNotice message={message} onDismiss={() => setMessage('')} />
      <ErrorNotice message={sessions.error} retry={sessions.reload} />
      <div className="toolbar">
        <label className="search-field">
          Oturum ara
          <input
            className="form-control"
            type="search"
            placeholder="Kullanıcı veya IP adresi"
            value={search}
            onChange={e => { setSearch(e.target.value); setPage(1); }}
          />
        </label>
      </div>
      {sessions.loading ? <Loading message="Oturumlar yükleniyor…" /> : sessions.data && (
        <>
          <div className="table-container">
            <table>
              <caption className="sr-only">Aktif oturum listesi</caption>
              <thead>
                <tr>
                  <th scope="col">Kullanıcı</th>
                  <th scope="col">IP adresi</th>
                  <th scope="col">Başlangıç</th>
                  <th scope="col">Bitiş</th>
                  <th scope="col">Durum</th>
                  <th scope="col">İşlem</th>
                </tr>
              </thead>
              <tbody>
                {items.map(session => (
                  <tr key={session.tokenId} className={session.isCurrentSession ? 'current-session' : ''}>
                    <td>
                      <strong>{session.fullName}</strong>
                      <div className="muted">{session.userEmail}</div>
                    </td>
                    <td>{session.ipAddress}</td>
                    <td>{formatDate(session.createdDate)}</td>
                    <td>{formatDate(session.expirationDate)}</td>
                    <td>
                      <span className={`badge badge-${session.isCurrentSession ? 'primary' : 'success'}`}>
                        {session.isCurrentSession ? 'Bu oturum' : 'Aktif'}
                      </span>
                    </td>
                    <td>
                      {!session.isCurrentSession && (
                        <button
                          type="button"
                          className="btn btn-danger compact"
                          aria-label={`${session.userEmail}: oturumu kapat`}
                          onClick={() => { setMessage(''); setTarget(session); setError(''); }}
                        >
                          <ShieldBan size={16} aria-hidden="true" />Kapat
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
                {!items.length && (
                  <tr>
                    <td colSpan={6} className="empty-state">
                      {hasSearch ? 'Aramanıza uygun aktif oturum bulunamadı.' : 'Gösterilecek aktif oturum bulunamadı.'}
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
          <Pagination page={currentPage} total={totalCount} pageSize={PAGE_SIZE} onChange={setPage} />
        </>
      )}
      {target && (
        <Modal title="Oturumu kapat" busy={busy} onClose={() => setTarget(null)}>
          <ErrorNotice message={error} />
          <p><strong>{target.userEmail}</strong> kullanıcısının {target.ipAddress} adresindeki oturumu sonlandırılacak.</p>
          <div className="modal-actions">
            <button type="button" className="btn btn-outline" disabled={busy} onClick={() => setTarget(null)}>Vazgeç</button>
            <button type="button" className="btn btn-danger" disabled={busy} onClick={() => { void kill(); }}>
              {busy ? 'Kapatılıyor…' : 'Oturumu kapat'}
            </button>
          </div>
        </Modal>
      )}
    </div>
  );
}
