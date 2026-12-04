import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Copy, Download, ShieldCheck, ShieldOff } from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import { useState, type FormEvent } from 'react';

import { errorMessage, isApiError, type ApiError } from '@/api/errors';
import {
  getGetApiAuth2faQueryOptions,
  postApiAuth2faDisable,
  postApiAuth2faEnable,
  postApiAuth2faSetup,
} from '@/api/generated/endpoints/two-factor-authentication/two-factor-authentication';
import type { TwoFactorSetupDto, TwoFactorStatusDto } from '@/api/generated/model';
import { Button, CodeInput, Field, Input, Skeleton, toast } from '@/components/ui';

/** Groups of four, upper case, so the key is easier to type into an app by hand. */
function groupKey(key: string) {
  const clean = key.replace(/\s/g, '').toUpperCase();
  return clean.match(/.{1,4}/g)?.join(' ') ?? clean;
}

/**
 * Two-step login with an authenticator app (TOTP): set up with a QR code, confirm with a code,
 * save the recovery codes; or turn it off again.
 */
export function TwoFactorSettings() {
  const queryClient = useQueryClient();
  const statusQuery = getGetApiAuth2faQueryOptions<TwoFactorStatusDto, ApiError>();
  const status = useQuery(statusQuery);
  const [setup, setSetup] = useState<TwoFactorSetupDto | null>(null);
  const [recoveryCodes, setRecoveryCodes] = useState<string[] | null>(null);

  const refresh = () => queryClient.invalidateQueries({ queryKey: statusQuery.queryKey });

  const start = useMutation<TwoFactorSetupDto, ApiError>({
    mutationFn: () => postApiAuth2faSetup(),
    onSuccess: setSetup,
    onError: (error) => toast.error("Couldn't start the setup", errorMessage(error)),
  });

  if (status.isPending) return <Skeleton className="h-32 w-full" />;
  if (status.isError) return <p className="text-sm text-danger">{errorMessage(status.error)}</p>;

  if (recoveryCodes) {
    return (
      <RecoveryCodes
        codes={recoveryCodes}
        onDone={() => {
          setRecoveryCodes(null);
          void refresh();
        }}
      />
    );
  }

  if (setup) {
    return (
      <SetupStep
        setup={setup}
        onCancel={() => setSetup(null)}
        onEnabled={(codes) => {
          setSetup(null);
          setRecoveryCodes(codes);
          toast.success('Two-step login is on', 'Save your recovery codes before you go.');
        }}
      />
    );
  }

  if (status.data.enabled) {
    return (
      <EnabledState
        recoveryCodesLeft={status.data.recoveryCodesLeft}
        onDisabled={() => void refresh()}
      />
    );
  }

  return (
    <div className="flex flex-col items-start gap-4">
      <p className="flex items-center gap-2 text-ink-muted">
        <ShieldOff className="size-5 text-ink-faint" aria-hidden="true" />
        Off. Logging in needs only your password.
      </p>
      <p className="max-w-prose text-sm text-ink-faint">
        With two-step login on, you also enter a 6-digit code from an authenticator app (Google
        Authenticator, Microsoft Authenticator, 1Password and others) when you log in.
      </p>
      <Button onClick={() => start.mutate()} loading={start.isPending}>
        Set up two-step login
      </Button>
    </div>
  );
}

function SetupStep({
  setup,
  onCancel,
  onEnabled,
}: {
  setup: TwoFactorSetupDto;
  onCancel: () => void;
  onEnabled: (recoveryCodes: string[]) => void;
}) {
  const [code, setCode] = useState('');
  const [error, setError] = useState<string | null>(null);
  const enable = useMutation<{ recoveryCodes: string[] }, ApiError, string>({
    mutationFn: (value) => postApiAuth2faEnable({ code: value }),
  });

  async function submit(value = code) {
    if (value.length !== 6) {
      setError('Enter all 6 digits.');
      return;
    }
    try {
      const result = await enable.mutateAsync(value);
      onEnabled(result.recoveryCodes);
    } catch (e) {
      setCode('');
      setError(
        isApiError(e) && (e.status === 401 || e.status === 422)
          ? "That code didn't match. Use the code your app shows right now."
          : errorMessage(e),
      );
    }
  }

  return (
    <div className="grid grid-cols-1 gap-8 md:grid-cols-12">
      <div className="flex flex-col gap-3 md:col-span-5">
        <p className="text-sm text-ink-muted">1. Scan this with your authenticator app.</p>
        {/* Light background so every phone camera can read it. */}
        <div className="self-start rounded-md bg-ink p-3">
          <QRCodeSVG
            value={setup.otpauthUri}
            size={176}
            bgColor="transparent"
            fgColor="currentColor"
            className="text-surface"
            title="QR code for your authenticator app"
          />
        </div>
        <p className="text-sm text-ink-faint">Can't scan it? Type this key into the app instead:</p>
        <code className="self-start rounded-sm bg-surface-raised px-2 py-1 font-ui text-sm tracking-wide text-ink">
          {groupKey(setup.sharedKey)}
        </code>
      </div>
      <form
        className="flex flex-col gap-4 md:col-span-7"
        noValidate
        onSubmit={(e: FormEvent) => {
          e.preventDefault();
          void submit();
        }}
      >
        <Field label="2. Enter the 6-digit code it shows" required error={error ?? undefined}>
          <CodeInput
            value={code}
            onValueChange={(v) => {
              setCode(v);
              setError(null);
            }}
            onComplete={(v) => void submit(v)}
            disabled={enable.isPending}
            focusOnMount
          />
        </Field>
        <div className="flex gap-2">
          <Button type="submit" loading={enable.isPending}>
            Turn on
          </Button>
          <Button variant="secondary" onClick={onCancel} disabled={enable.isPending}>
            Cancel
          </Button>
        </div>
      </form>
    </div>
  );
}

function RecoveryCodes({ codes, onDone }: { codes: string[]; onDone: () => void }) {
  const text = codes.join('\n');

  async function copy() {
    try {
      await navigator.clipboard.writeText(text);
      toast.success('Recovery codes copied');
    } catch {
      toast.error("Couldn't copy", 'Select the codes and copy them by hand.');
    }
  }

  function download() {
    const url = URL.createObjectURL(
      new Blob([`Dreamweaver recovery codes\n\n${text}\n`], { type: 'text/plain' }),
    );
    const link = document.createElement('a');
    link.href = url;
    link.download = 'dreamweaver-recovery-codes.txt';
    link.click();
    URL.revokeObjectURL(url);
  }

  return (
    <div className="flex flex-col gap-4">
      <p className="max-w-prose text-ink-muted">
        If you lose your phone, each of these codes lets you log in once. They're shown only now, so
        keep them somewhere safe.
      </p>
      <ol className="max-w-md grid grid-cols-2 gap-x-6 gap-y-1.5 rounded-md border border-hairline bg-surface-sunken p-4 font-ui text-sm tracking-wide text-ink tabular-nums">
        {codes.map((c) => (
          <li key={c}>{c}</li>
        ))}
      </ol>
      <div className="flex flex-wrap gap-2">
        <Button variant="secondary" onClick={() => void copy()}>
          <Copy className="size-4" aria-hidden="true" />
          Copy
        </Button>
        <Button variant="secondary" onClick={download}>
          <Download className="size-4" aria-hidden="true" />
          Download
        </Button>
        <Button onClick={onDone}>I've saved them</Button>
      </div>
    </div>
  );
}

function EnabledState({
  recoveryCodesLeft,
  onDisabled,
}: {
  recoveryCodesLeft: number;
  onDisabled: () => void;
}) {
  const [code, setCode] = useState('');
  const [error, setError] = useState<string | null>(null);
  const disable = useMutation<void, ApiError, string>({
    mutationFn: (value) => postApiAuth2faDisable({ code: value }),
  });

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!code.trim()) {
      setError('Enter a code from your app or a recovery code.');
      return;
    }
    try {
      await disable.mutateAsync(code.trim());
      toast.success('Two-step login is off');
      setCode('');
      onDisabled();
    } catch (e) {
      setError(
        isApiError(e) && (e.status === 401 || e.status === 422)
          ? "That code didn't match."
          : errorMessage(e),
      );
    }
  }

  return (
    <div className="flex flex-col gap-5">
      <p className="flex items-center gap-2 text-ink">
        <ShieldCheck className="size-5 text-success" aria-hidden="true" />
        On. {recoveryCodesLeft} {recoveryCodesLeft === 1 ? 'recovery code' : 'recovery codes'} left.
      </p>
      <form onSubmit={(e) => void submit(e)} noValidate className="flex max-w-form flex-col gap-3">
        <Field
          label="Turn it off"
          helper="Enter the code from your app, or one of your recovery codes."
          error={error ?? undefined}
        >
          <Input
            value={code}
            onChange={(e) => {
              setCode(e.target.value);
              setError(null);
            }}
            autoComplete="one-time-code"
            spellCheck={false}
          />
        </Field>
        <Button
          type="submit"
          variant="secondary"
          loading={disable.isPending}
          className="self-start"
        >
          Turn off two-step login
        </Button>
      </form>
    </div>
  );
}
