import { X } from 'lucide-react';

export function ErrorNotice({ message, retry }: { message: string; retry?: () => void }) {
  if (!message) return null;
  return (
    <div className="notice notice-error" role="alert">
      <span>{message}</span>
      {retry && <button type="button" className="btn btn-outline" onClick={retry}>Tekrar dene</button>}
    </div>
  );
}

export function Loading({ message = 'Yükleniyor…' }: { message?: string }) {
  return (
    <div className="loading-state" role="status">
      <span className="spinner" aria-hidden="true" />
      {message}
    </div>
  );
}

export function SuccessNotice({ message, onDismiss }: { message: string; onDismiss?: () => void }) {
  if (!message) return null;
  return (
    <div className="notice notice-success" role="status">
      <span>{message}</span>
      {onDismiss && (
        <button type="button" className="icon-button notice-dismiss" aria-label="Bildirimi kapat" onClick={onDismiss}>
          <X size={16} aria-hidden="true" />
        </button>
      )}
    </div>
  );
}
