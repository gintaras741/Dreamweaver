import { LogIn, LogOut, UserPlus } from 'lucide-react';
import { Dialog as RadixDialog } from 'radix-ui';
import { useState } from 'react';
import { Link, NavLink, useNavigate } from 'react-router';

import { ACCOUNT_NAV, canSee, MAIN_NAV } from '@/app/navigation';
import { Wordmark } from '@/components/brand/Logo';
import { Avatar, toast } from '@/components/ui';
import { useAuth } from '@/features/auth/auth-context';
import { cn } from '@/lib/cn';

const drawerLink =
  'flex h-12 items-center gap-3 rounded-sm px-3 text-base text-ink-muted transition-colors duration-fast ' +
  'hover:bg-surface-hover hover:text-ink aria-[current=page]:bg-accent-soft aria-[current=page]:text-ink';

/** Three bars that morph into an ×. */
function MenuIcon({ open }: { open: boolean }) {
  const bar =
    'absolute left-0 h-px w-5 bg-current transition-[transform,opacity] duration-base ease-out';
  return (
    <span aria-hidden="true" className="relative block h-3.5 w-5">
      <span className={cn(bar, 'top-0', open && 'translate-y-1.75 rotate-45')} />
      <span className={cn(bar, 'top-1.75', open && 'opacity-0')} />
      <span className={cn(bar, 'top-3.5', open && '-translate-y-1.75 -rotate-45')} />
    </span>
  );
}

/** Below 768px the navigation moves into a drawer that slides in from the right. */
export function MobileNav() {
  const [open, setOpen] = useState(false);
  const { user, signOut } = useAuth();
  const navigate = useNavigate();
  const close = () => setOpen(false);
  const navItems = MAIN_NAV.filter((item) => canSee(item, user));
  // Account links that aren't already in the main list (e.g. Security).
  const accountItems = ACCOUNT_NAV.filter(
    (item) => canSee(item, user) && !navItems.some((n) => n.to === item.to),
  );

  async function logOut() {
    close();
    await signOut();
    toast.success('Logged out', 'See you next time.');
    void navigate('/');
  }

  return (
    <RadixDialog.Root open={open} onOpenChange={setOpen}>
      <RadixDialog.Trigger
        aria-label="Open menu"
        className="flex size-10 items-center justify-center rounded-sm text-header-ink md:hidden"
      >
        <MenuIcon open={open} />
      </RadixDialog.Trigger>
      <RadixDialog.Portal>
        <RadixDialog.Overlay className="fixed inset-0 z-40 bg-scrim data-[state=closed]:animate-overlay-out data-[state=open]:animate-overlay-in md:hidden" />
        <RadixDialog.Content className="fixed inset-y-0 right-0 z-50 flex w-5/6 max-w-form flex-col border-l border-hairline bg-surface-sunken data-[state=closed]:animate-drawer-out data-[state=open]:animate-drawer-in md:hidden">
          <div className="flex h-header shrink-0 items-center justify-between border-b border-hairline px-gutter">
            <Wordmark />
            <RadixDialog.Close
              aria-label="Close menu"
              className="flex size-10 items-center justify-center rounded-sm text-ink"
            >
              <MenuIcon open />
            </RadixDialog.Close>
          </div>
          <RadixDialog.Title className="sr-only">Menu</RadixDialog.Title>
          <RadixDialog.Description className="sr-only">Site navigation</RadixDialog.Description>

          {navItems.length > 0 && (
            <nav aria-label="Main" className="border-b border-hairline p-3">
              <ul className="flex flex-col gap-1">
                {navItems.map((item) => (
                  <li key={item.label}>
                    <NavLink to={item.to} end={item.end} onClick={close} className={drawerLink}>
                      <item.icon className="size-5" aria-hidden="true" />
                      {item.label}
                    </NavLink>
                  </li>
                ))}
              </ul>
            </nav>
          )}

          <div className="overflow-y-auto p-3">
            {user ? (
              <>
                <div className="flex items-center gap-3 px-3 py-3">
                  <Avatar name={user.displayName} />
                  <div className="min-w-0">
                    <p className="truncate text-sm text-ink">{user.displayName}</p>
                    <p className="truncate text-xs text-ink-faint">{user.email}</p>
                  </div>
                </div>
                {accountItems.map((item) => (
                  <NavLink key={item.label} to={item.to} onClick={close} className={drawerLink}>
                    <item.icon className="size-5" aria-hidden="true" />
                    {item.label}
                  </NavLink>
                ))}
                <button
                  type="button"
                  onClick={() => void logOut()}
                  className={cn(drawerLink, 'w-full')}
                >
                  <LogOut className="size-5" aria-hidden="true" />
                  Log out
                </button>
              </>
            ) : (
              <ul className="flex flex-col gap-1">
                <li>
                  <Link to="/login" onClick={close} className={drawerLink}>
                    <LogIn className="size-5" aria-hidden="true" />
                    Log in
                  </Link>
                </li>
                <li>
                  <Link to="/register" onClick={close} className={drawerLink}>
                    <UserPlus className="size-5" aria-hidden="true" />
                    Create account
                  </Link>
                </li>
              </ul>
            )}
          </div>
        </RadixDialog.Content>
      </RadixDialog.Portal>
    </RadixDialog.Root>
  );
}
