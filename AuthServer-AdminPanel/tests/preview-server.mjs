// Disposable UI fixture. Not imported into the app or included in the production build.
// Run after npm run build; open http://127.0.0.1:4173. No real accounts or credentials.
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { resolve, extname } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../dist/', import.meta.url));
let signedIn = true;
const roles = [{ id: 'admin', name: 'SuperAdmin' }, { id: 'basic', name: 'Basic' }, { id: 'lab', name: 'LabManager' }];
const catalog = ['Permissions.Laboratories.View', 'Permissions.Laboratories.Create', 'Permissions.Laboratories.Edit', 'Permissions.Laboratories.Delete'];
const permissions = { admin: [], basic: [], lab: [catalog[0]] };
const users = Array.from({ length: 24 }, (_, i) => ({
  id: `user-${i}`,
  firstName: i ? 'Deneme' : 'Test',
  lastName: i ? String(i) : 'Yönetici',
  fullName: i ? `Deneme ${i}` : 'Test Yönetici',
  email: i ? `user${i}@example.test` : 'admin@example.test',
  isActive: i % 5 !== 4,
  roles: i ? ['Basic'] : ['SuperAdmin']
}));
const sessions = [
  { tokenId: 'current', userEmail: users[0].email, fullName: 'Test Yönetici', ipAddress: '127.0.0.1', createdDate: new Date().toISOString(), expirationDate: new Date(Date.now() + 43200000).toISOString(), isCurrentSession: true },
  { tokenId: 'other', userEmail: users[1].email, fullName: 'Deneme 1', ipAddress: '192.0.2.10', createdDate: new Date().toISOString(), expirationDate: new Date(Date.now() + 43200000).toISOString(), isCurrentSession: false }
];
const auditLogs = [
  { id: 'audit-1', userId: 'user-0', userEmail: users[0].email, action: 'AdminPanelLogin', entityName: 'AppUser', entityId: 'user-0', ipAddress: '127.0.0.1', createdDate: new Date().toISOString(), details: JSON.stringify({ schemaVersion: 1, correlationId: 'fixture-1', outcome: 'Succeeded', changes: { SessionId: 'current' } }) }
];

function paginate(items, url) {
  const page = Math.max(1, Number(url.searchParams.get('page') || 1));
  const pageSize = Math.min(100, Math.max(1, Number(url.searchParams.get('pageSize') || 20)));
  const totalCount = items.length;
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  return {
    items: items.slice((page - 1) * pageSize, page * pageSize),
    page,
    pageSize,
    totalCount,
    totalPages,
    hasPreviousPage: page > 1,
    hasNextPage: page < totalPages
  };
}

createServer(async (req, res) => {
  const url = new URL(req.url, 'http://localhost');
  const path = url.pathname;
  const reply = (data, status = 200, message) => {
    res.writeHead(status, { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
    res.end(JSON.stringify({ succeeded: status < 400, data, message }));
  };
  if (path.startsWith('/api/')) {
    let raw = '';
    for await (const chunk of req) raw += chunk;
    const body = raw ? JSON.parse(raw) : {};
    if (path === '/api/admin-session') return reply({ user: signedIn ? { ...users[0], fullName: 'Test Yönetici' } : null, csrfToken: 'fixture-csrf', expiresAt: signedIn ? new Date(Date.now() + 43200000).toISOString() : null });
    if (path === '/api/admin-session/login') { signedIn = true; return reply({ user: { ...users[0], fullName: 'Test Yönetici' }, csrfToken: 'fixture-csrf', expiresAt: new Date(Date.now() + 43200000).toISOString() }); }
    if (path === '/api/admin-session/logout') { signedIn = false; return reply({ user: null, csrfToken: 'fixture-csrf', expiresAt: null }); }
    if (!signedIn) return reply(null, 401, 'Oturum sona erdi.');
    if (path === '/api/UserManagement/all-users') return reply(users);
    if (path === '/api/UserManagement/users') {
      const search = (url.searchParams.get('search') || '').toLowerCase();
      const status = url.searchParams.get('status') || '';
      const filtered = users.filter(u =>
        (!search || `${u.firstName} ${u.lastName} ${u.email} ${u.roles.join(' ')}`.toLowerCase().includes(search)) &&
        (!status || u.isActive === (status === 'active')));
      return reply(paginate(filtered, url));
    }
    if (path === '/api/RoleManagement/roles') return reply(roles);
    if (path === '/api/RoleManagement/permissions') {
      if (req.method === 'POST') { permissions[body.roleId] = body.permissions; return reply(true); }
      return reply(catalog);
    }
    if (path.startsWith('/api/RoleManagement/role-permissions/')) return reply((permissions[path.split('/').pop()] || []).map(permissionName => ({ permissionName })));
    if (path === '/api/UserManagement/update-user') { Object.assign(users.find(u => u.id === body.userId), body); return reply(true); }
    if (path === '/api/UserManagement/update-status') {
      if (body.userId === 'user-0') return reply(null, 400, 'Son aktif yönetici pasifleştirilemez.');
      Object.assign(users.find(u => u.id === body.userId), { isActive: body.isActive });
      return reply(true);
    }
    if (path === '/api/SessionManagement/active-sessions') return reply(sessions);
    if (path === '/api/SessionManagement/sessions') {
      const search = (url.searchParams.get('search') || '').toLowerCase();
      const filtered = sessions.filter(s => !search || `${s.fullName} ${s.userEmail} ${s.ipAddress}`.toLowerCase().includes(search));
      return reply(paginate(filtered, url));
    }
    if (path === '/api/SessionManagement/kill-session') {
      const index = sessions.findIndex(s => s.tokenId === body.tokenId);
      if (index >= 0) sessions.splice(index, 1);
      return reply(true);
    }
    if (path === '/api/Audit/logs') {
      const search = (url.searchParams.get('search') || '').toLowerCase();
      const action = url.searchParams.get('action') || '';
      const filtered = auditLogs.filter(a =>
        (!action || a.action === action) &&
        (!search || `${a.userEmail} ${a.action} ${a.entityName} ${a.entityId} ${a.ipAddress}`.toLowerCase().includes(search)));
      return reply(paginate(filtered, url));
    }
    if (path === '/api/Dashboard/stats') {
      const activeUsers = users.filter(u => u.isActive).length;
      return reply({
        totalUsers: users.length,
        activeUsers,
        passiveUsers: users.length - activeUsers,
        totalRoles: roles.length,
        totalActiveSessions: sessions.length,
        latestActivities: auditLogs.map(a => ({ userEmail: a.userEmail, action: a.action, date: a.createdDate, ipAddress: a.ipAddress }))
      });
    }
    return reply(null, 400, 'Test ortamında bu işlem için örnek hata.');
  }
  const file = resolve(root, '.' + path);
  if (!file.startsWith(root)) { res.writeHead(403); res.end(); return; }
  let data;
  try { data = await readFile(file); } catch { data = await readFile(resolve(root, 'index.html')); }
  const type = { '.css': 'text/css', '.js': 'text/javascript', '.svg': 'image/svg+xml' }[extname(file)] || 'text/html';
  res.writeHead(200, { 'Content-Type': type });
  res.end(data);
}).listen(4173, '127.0.0.1', () => console.log('Disposable panel fixture: http://127.0.0.1:4173'));
