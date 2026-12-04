import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';

/**
 * Warns before leaving a page with unsaved changes.
 * - Reload / close tab: the browser's own "leave site?" prompt (beforeunload).
 * - Clicking a link inside the app: the click is held back and `pendingPath` is set, so the page
 *   can show its own confirm dialog. React Router's useBlocker needs a data router, which this app
 *   doesn't use (BrowserRouter), so links are caught here instead. The browser back button isn't.
 */
export function useUnsavedChangesGuard(dirty: boolean) {
  const navigate = useNavigate();
  const [pendingPath, setPendingPath] = useState<string | null>(null);
  const bypass = useRef(false);

  useEffect(() => {
    if (!dirty) return;

    const onBeforeUnload = (event: BeforeUnloadEvent) => {
      if (bypass.current) return;
      event.preventDefault();
    };

    const onClick = (event: MouseEvent) => {
      if (bypass.current || event.defaultPrevented || event.button !== 0) return;
      if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
      const anchor = event.target instanceof Element ? event.target.closest('a') : null;
      if (!anchor || anchor.target === '_blank' || anchor.hasAttribute('download')) return;
      const url = new URL(anchor.href, window.location.href);
      if (url.origin !== window.location.origin) return;
      if (url.pathname === window.location.pathname && url.search === window.location.search)
        return;
      // Capture phase on document runs before React's handlers, so the router never sees it.
      event.preventDefault();
      event.stopPropagation();
      setPendingPath(url.pathname + url.search + url.hash);
    };

    window.addEventListener('beforeunload', onBeforeUnload);
    document.addEventListener('click', onClick, true);
    return () => {
      window.removeEventListener('beforeunload', onBeforeUnload);
      document.removeEventListener('click', onClick, true);
    };
  }, [dirty]);

  /** Navigate without asking (after a save, or when the user chose to discard). */
  const leave = useCallback(
    (path: string, options?: { replace?: boolean }) => {
      bypass.current = true;
      setPendingPath(null);
      void navigate(path, options);
    },
    [navigate],
  );

  return {
    pendingPath,
    stay: () => setPendingPath(null),
    leave,
  };
}
