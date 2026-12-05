import { useState } from 'react';
import { RefreshCw, Eye } from 'lucide-react';
import { useResource } from '../hooks/useResource';
import { ErrorNotice, Loading } from '../components/Feedback';
import { Modal } from '../components/Modal';
import { Pagination } from '../components/Pagination';
import { buildQuery, formatDate, type AuditLogEntry, type PagedResult } from '../types';

const PAGE_SIZE = 20;

const AUDIT_ACTIONS = [
  'Login',
  'AdminPanelLogin',
  'RefreshTokenReplayDetected',
  'CreateUserByAdmin',
  'UpdateUserInfo',
  'AdminChangePassword',
  'AssignRolesCommand',
  'UpdateUserStatusCommand',
  'RevokeAllTokensCommand',
  'CreateRoleCommand',
  'UpdateRoleCommand',
  'DeleteRoleCommand',
  'UpdateRolePermissions',
  'KillSession'
];

function formatJson(raw: string) {
  try {
    return JSON.stringify(JSON.parse(raw), null, 2);
  } catch {
    return raw;
  }
}

export default function AuditLogs() {
  const [search, setSearch] = useState('');
  const [actionFilter, setActionFilter] = useState('');
  const [page, setPage] = useState(1);
  const [selected, setSelected] = useState<AuditLogEntry | null>(null);

  const query = buildQuery({
    page,
    pageSize: PAGE_SIZE,
    search: search.trim() || undefined,
    action: actionFilter || undefined
  });
  const logs = useResource<PagedResult<AuditLogEntry>>(`/Audit/logs${query}`, 0, { keepPreviousData: true });

  const items = logs.data?.items ?? [];
  const totalCount = logs.data?.totalCount ?? 0;
  const currentPage = logs.data?.page ?? page;
  const hasFilters = Boolean(search.trim() || actionFilter);

  return (
    <div className="fade-in">
      <div className="page-header split">
        <div>
          <h1>Denetim günlüğü</h1>
          <p>Yönetim işlemleri ve güvenlik olaylarının değiştirilemez kaydı.</p>
        </div>
        <button type="button" className="btn btn-outline" onClick={logs.reload} disabled={logs.refreshing}>
          <RefreshCw size={17} aria-hidden="true" />
          {logs.refreshing ? 'Yenileniyor…' : 'Yenile'}
        </button>
      </div>
      <ErrorNotice message={logs.error} retry={logs.reload} />
      <div className="toolbar">
        <label className="search-field">
          Kayıt ara
          <input
            className="form-control"
            type="search"
            value={search}
            placeholder="E-posta, işlem, hedef ID veya IP"
            onChange={e => { setSearch(e.target.value); setPage(1); }}
          />
        </label>
        <label>
          İşlem türü
          <select className="form-control" value={actionFilter} onChange={e => { setActionFilter(e.target.value); setPage(1); }}>
            <option value="">Tümü</option>
            {AUDIT_ACTIONS.map(action => <option key={action} value={action}>{action}</option>)}
          </select>
        </label>
      </div>
      {logs.loading ? <Loading message="Denetim kayıtları yükleniyor…" /> : logs.data && (
        <>
          <div className="table-container">
            <table>
              <caption className="sr-only">Denetim günlüğü kayıtları</caption>
              <thead>
                <tr>
                  <th scope="col">Tarih</th>
                  <th scope="col">Aktör</th>
                  <th scope="col">İşlem</th>
                  <th scope="col">Hedef</th>
                  <th scope="col">IP adresi</th>
                  <th scope="col">Detay</th>
                </tr>
              </thead>
              <tbody>
                {items.map(entry => (
                  <tr key={entry.id}>
                    <td>{formatDate(entry.createdDate)}</td>
                    <td>{entry.userEmail}</td>
                    <td><span className="badge badge-primary">{entry.action}</span></td>
                    <td>
                      <div>{entry.entityName}</div>
                      <div className="muted mono">{entry.entityId}</div>
                    </td>
                    <td>{entry.ipAddress}</td>
                    <td>
                      <button
                        type="button"
                        className="icon-button"
                        title="Detayları görüntüle"
                        aria-label={`${entry.action}: detayları görüntüle`}
                        onClick={() => setSelected(entry)}
                      >
                        <Eye size={17} aria-hidden="true" />
                      </button>
                    </td>
                  </tr>
                ))}
                {!items.length && (
                  <tr>
                    <td colSpan={6} className="empty-state">
                      {hasFilters ? 'Filtrenize uygun denetim kaydı bulunamadı.' : 'Henüz denetim kaydı yok.'}
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
          <Pagination page={currentPage} total={totalCount} pageSize={PAGE_SIZE} onChange={setPage} />
        </>
      )}
      {selected && (
        <Modal title={`Denetim kaydı: ${selected.action}`} onClose={() => setSelected(null)}>
          <p className="modal-description">
            {selected.userEmail} · {formatDate(selected.createdDate)} · {selected.ipAddress}
          </p>
          <p className="modal-description mono">
            {selected.entityName} / {selected.entityId}
          </p>
          <pre className="audit-details-pre">{formatJson(selected.details)}</pre>
          <div className="modal-actions">
            <button type="button" className="btn btn-outline" onClick={() => setSelected(null)}>Kapat</button>
          </div>
        </Modal>
      )}
    </div>
  );
}
