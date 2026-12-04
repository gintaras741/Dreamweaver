import { ChevronDown, LogIn, LogOut } from 'lucide-react';
import { Link, NavLink, useNavigate } from 'react-router';

import { ACCOUNT_NAV, canSee, MAIN_NAV } from '@/app/navigation';
import { Wordmark } from '@/components/brand/Logo';
import {
  Avatar,
  Button,
  Menu,
  MenuContent,
  MenuItem,
  MenuLabel,
  MenuSeparator,
  MenuTrigger,
  toast,
} from '@/components/ui';
import { useAuth } from '@/features/auth/auth-context';
import { cn } from '@/lib/cn';

import { MobileNav } from './MobileNav';
import { PageContainer } from './PageContainer';

// Header links: sans, header ink, with an accent underline that grows from the centre.
const navLinkClasses =
  'relative inline-flex items-center gap-2 py-2 text-sm text-header-ink-muted transition-colors duration-fast hover:text-header-ink ' +
  'after:absolute after:inset-x-0 after:bottom-0 after:h-px after:origin-center after:scale-x-0 after:bg-accent ' +
  'after:transition-transform after:duration-base after:ease-out hover:after:scale-x-100 ' +
  'aria-[current=page]:text-header-ink aria-[current=page]:after:scale-x-100';

export function Header({ blend = false }: { blend?: boolean }) {
  const { user } = useAuth();
  const navItems = MAIN_NAV.filter((item) => canSee(item, user));

  return (
    <header
      className={cn(
        'sticky top-0 z-30 border-b bg-header-bg text-header-ink',
        blend ? 'border-transparent' : 'border-hairline',
      )}
    >
      <PageContainer className="flex h-header items-center gap-10">
        <Link to="/" className="rounded-sm" aria-label="Dreamweaver, home">
          <Wordmark />
        </Link>

        {navItems.length > 0 && (
          <nav aria-label="Main" className="hidden md:block">
            <ul className="flex items-center gap-7">
              {navItems.map((item) => (
                <li key={item.label}>
                  <NavLink to={item.to} end={item.end} className={navLinkClasses}>
                    <item.icon className="size-4" aria-hidden="true" />
                    {item.label}
                  </NavLink>
                </li>
              ))}
            </ul>
          </nav>
        )}

        <div className="ml-auto flex items-center gap-2">
          {user ? (
            <UserMenu />
          ) : (
            <div className="hidden items-center gap-1 md:flex">
              <Link to="/login" className={cn(navLinkClasses, 'mr-4')}>
                <LogIn className="size-4" aria-hidden="true" />
                Log in
              </Link>
              <Button asChild size="sm" variant="secondary">
                <Link to="/register">Create account</Link>
              </Button>
            </div>
          )}
          <MobileNav />
        </div>
      </PageContainer>
    </header>
  );
}

function UserMenu() {
  const { user, signOut } = useAuth();
  const navigate = useNavigate();
  if (!user) return null;

  async function logOut() {
    await signOut();
    toast.success('Logged out', 'See you next time.');
    void navigate('/');
  }

  return (
    <Menu>
      <MenuTrigger className="group hidden items-center gap-2 rounded-sm py-1 pr-1 pl-1 text-sm text-header-ink-muted transition-colors duration-fast hover:text-header-ink data-[state=open]:text-header-ink md:flex">
        <Avatar name={user.displayName} />
        <span className="max-w-40 truncate">{user.displayName}</span>
        <ChevronDown
          className="size-4 transition-transform duration-base group-data-[state=open]:rotate-180"
          aria-hidden="true"
        />
      </MenuTrigger>
      <MenuContent>
        <MenuLabel>
          <span className="block truncate text-sm text-ink">{user.displayName}</span>
          <span className="block truncate text-xs text-ink-faint">
            {user.email}
            {user.role === 'Admin' && ', admin'}
          </span>
        </MenuLabel>
        <MenuSeparator />
        {ACCOUNT_NAV.filter((item) => canSee(item, user)).map((item) => (
          <MenuItem
            key={item.label}
            icon={<item.icon className="size-4" />}
            onSelect={() => void navigate(item.to)}
          >
            {item.label}
          </MenuItem>
        ))}
        <MenuSeparator />
        <MenuItem icon={<LogOut className="size-4" />} onSelect={() => void logOut()}>
          Log out
        </MenuItem>
      </MenuContent>
    </Menu>
  );
}
