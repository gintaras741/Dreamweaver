import { LogOut } from 'lucide-react';
import { useState } from 'react';
import { useNavigate } from 'react-router';

import { errorMessage } from '@/api/errors';
import { postApiAuthLogoutAll } from '@/api/generated/endpoints/auth/auth';
import { PageContainer } from '@/components/layout/PageContainer';
import { Button, ConfirmDialog, toast } from '@/components/ui';
import { TwoFactorSettings } from '@/features/account/TwoFactorSettings';
import { useAuth } from '@/features/auth/auth-context';

export function SecuritySettingsPage() {
  const { user, signOut } = useAuth();
  const navigate = useNavigate();
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);

  async function logOutEverywhere() {
    setBusy(true);
    try {
      await postApiAuthLogoutAll();
      await signOut();
      toast.success('Logged out everywhere', 'Every device needs to log in again.');
      void navigate('/login', { replace: true });
    } catch (error) {
      toast.error("Couldn't log out everywhere", errorMessage(error));
      setBusy(false);
      setConfirming(false);
    }
  }

  return (
    <PageContainer className="py-12 md:py-16">
      <title>Security – Dreamweaver</title>
      <h1 className="text-4xl text-ink">Security</h1>
      <p className="mt-2 text-ink-muted">Signed in as {user?.email}.</p>

      <div className="mt-10 flex max-w-prose flex-col divide-y divide-hairline border-y border-hairline lg:max-w-none">
        <section className="grid grid-cols-1 gap-4 py-8 lg:grid-cols-12">
          <h2 className="text-xl text-ink lg:col-span-4">Two-step login</h2>
          <div className="lg:col-span-8">
            <TwoFactorSettings />
          </div>
        </section>

        <section className="grid grid-cols-1 gap-4 py-8 lg:grid-cols-12">
          <h2 className="text-xl text-ink lg:col-span-4">Sessions</h2>
          <div className="flex flex-col items-start gap-4 lg:col-span-8">
            <p className="max-w-prose text-ink-muted">
              Logged in on a computer you no longer use? Log out of every browser and device at
              once, including this one.
            </p>
            <Button variant="secondary" onClick={() => setConfirming(true)}>
              <LogOut className="size-4" aria-hidden="true" />
              Log out everywhere
            </Button>
          </div>
        </section>
      </div>

      <ConfirmDialog
        open={confirming}
        onOpenChange={setConfirming}
        title="Log out everywhere?"
        description="Every browser and device signed in to your account, including this one, will need to log in again."
        confirmLabel="Log out everywhere"
        loading={busy}
        onConfirm={() => void logOutEverywhere()}
      />
    </PageContainer>
  );
}
