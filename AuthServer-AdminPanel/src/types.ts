export interface User {
  id: string;
  firstName: string;
  lastName: string;
  fullName: string;
  email: string;
  isActive: boolean;
  roles: string[];
}

export interface Role {
  id: string;
  name: string;
}

export interface Permission {
  permissionName: string;
}

export interface ActiveSession {
  tokenId: string;
  userEmail: string;
  fullName: string;
  ipAddress: string;
  createdDate: string;
  expirationDate: string;
  isCurrentSession: boolean;
}

export interface DashboardStats {
  totalUsers: number;
  activeUsers: number;
  passiveUsers: number;
  totalRoles: number;
  totalActiveSessions: number;
  latestActivities: { userEmail: string; action: string; date: string; ipAddress: string }[];
}

export interface AuditLogEntry {
  id: string;
  userId: string;
  userEmail: string;
  action: string;
  entityName: string;
  entityId: string;
  ipAddress: string;
  createdDate: string;
  details: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export function buildQuery(params: Record<string, string | number | undefined | null>) {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value === undefined || value === null || value === '') continue;
    search.set(key, String(value));
  }
  const query = search.toString();
  return query ? `?${query}` : '';
}

export function formatDate(value: string) {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? '—' : date.toLocaleString('tr-TR');
}
