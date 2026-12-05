import { useCallback, useEffect, useState } from 'react';
import { request, errorMessage, isAbort } from '../api';

export interface ResourceOptions {
  keepPreviousData?: boolean;
}

export function useResource<T>(endpoint: string | null, pollMs = 0, options: ResourceOptions = {}) {
  const { keepPreviousData = false } = options;
  const [result, setResult] = useState<{
    endpoint: string | null;
    data: T | null;
    error: string;
    loading: boolean;
    refreshing: boolean;
  }>({ endpoint: null, data: null, error: '', loading: true, refreshing: false });
  const [version, setVersion] = useState(0);
  const reload = useCallback(() => setVersion(v => v + 1), []);

  useEffect(() => {
    if (!endpoint) return;
    const controller = new AbortController();
    let timer: ReturnType<typeof setTimeout> | undefined;

    const scheduleNext = () => {
      if (!pollMs || controller.signal.aborted) return;
      timer = setTimeout(() => {
        if (typeof document !== 'undefined' && document.visibilityState !== 'visible') {
          scheduleNext();
          return;
        }
        void load();
      }, pollMs);
    };

    const load = async () => {
      setResult(previous => ({
        ...previous,
        refreshing: previous.data !== null
      }));
      try {
        const data = await request<T>(endpoint, { signal: controller.signal });
        if (!controller.signal.aborted) {
          setResult({ endpoint, data, error: '', loading: false, refreshing: false });
        }
      } catch (error) {
        if (!controller.signal.aborted && !isAbort(error)) {
          setResult(previous => ({
            endpoint,
            data: previous.endpoint === endpoint || keepPreviousData ? previous.data : null,
            error: errorMessage(error),
            loading: false,
            refreshing: false
          }));
        }
      } finally {
        scheduleNext();
      }
    };

    void load();
    return () => {
      controller.abort();
      if (timer !== undefined) clearTimeout(timer);
    };
  }, [endpoint, version, pollMs, keepPreviousData]);

  const current = result.endpoint === endpoint;
  const data = current ? result.data : (keepPreviousData ? result.data : null);
  const loading = !!endpoint && (!current && !keepPreviousData ? true : (result.loading && data === null));
  const refreshing = !!endpoint && ((!current && keepPreviousData) || result.refreshing);

  return {
    data,
    error: current ? result.error : '',
    loading,
    refreshing,
    reload
  };
}
