export interface SessionUser {
  id: string;
  email: string;
  fullName: string;
  roles: string[];
}

export interface SessionData {
  user: SessionUser | null;
  csrfToken: string;
  expiresAt: string | null;
}

export interface AuthState extends SessionData {
  status: 'loading' | 'ready' | 'error';
  error: string | null;
}

let state: AuthState = { user: null, csrfToken: '', expiresAt: null, status: 'loading', error: null };
const listeners = new Set<() => void>();

function sameUser(left: SessionUser | null, right: SessionUser | null) {
  if (left === right) return true;
  if (!left || !right) return false;
  return left.id === right.id &&
    left.email === right.email &&
    left.fullName === right.fullName &&
    left.roles.length === right.roles.length &&
    left.roles.every((role, index) => role === right.roles[index]);
}

export const getSession = () => state;

export function setSession(value: Partial<AuthState>) {
  const next: AuthState = { ...state, ...value };
  if (next.status === state.status &&
    next.error === state.error &&
    next.csrfToken === state.csrfToken &&
    next.expiresAt === state.expiresAt &&
    sameUser(next.user, state.user)) {
    return;
  }
  state = next;
  listeners.forEach(listener => listener());
}

export function subscribe(listener: () => void) {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}
