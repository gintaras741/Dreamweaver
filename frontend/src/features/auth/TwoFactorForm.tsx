import { useCallback, useState, type FormEvent } from 'react';
import { Link, Navigate, useLocation, useNavigate, useSearchParams } from 'react-router';

import { ApiError, errorMessage } from '@/api/errors';
import { usePostApiAuth2faVerify } from '@/api/generated/endpoints/two-factor-authentication/two-factor-authentication';
import { Button, CodeInput, Field, Input, Notice, toast } from '@/components/ui';
import { safeNext } from '@/lib/safe-next';

import { useAuth } from './auth-context';

function readChallenge(state: unknown): string | null {
  if (typeof state === 'object' && state !== null && 'challengeToken' in state) {
    const token = (state as { challengeToken: unknown }).challengeToken;
    return typeof token === 'string' ? token : null;
  }
  return null;
}

/** Second login step: a 6-digit code from the authenticator app, or a recovery code. */
export function TwoFactorForm() {
  const { signIn } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [params] = useSearchParams();
  const next = safeNext(params.get('next'));
  const challengeToken = readChallenge(location.state);

  const [mode, setMode] = useState<'code' | 'recovery'>('code');
  const [code, setCode] = useState('');
  const [recoveryCode, setRecoveryCode] = useState('');
  const [localError, setLocalError] = useState<string | null>(null);
  const verify = usePostApiAuth2faVerify<ApiError>();
  const focusInput = useCallback((el: HTMLInputElement | null) => el?.focus(), []);

  // Arrived here without logging in first (e.g. a reload): start over.
  if (!challengeToken) return <Navigate to={`/login?next=${encodeURIComponent(next)}`} replace />;

  async function submit(value?: string) {
    if (!challengeToken) return;
    setLocalError(null);
    const totp = value ?? code;
    if (mode === 'code' && totp.length !== 6) {
      setLocalError('Enter all 6 digits.');
      return;
    }
    if (mode === 'recovery' && !recoveryCode.trim()) {
      setLocalError('Enter one of your recovery codes.');
      return;
    }
    try {
      const result = await verify.mutateAsync({
        data:
          mode === 'code'
            ? { challengeToken, code: totp }
            : { challengeToken, recoveryCode: recoveryCode.trim() },
      });
      signIn(result.accessToken, result.user);
      toast.success(`Welcome back, ${result.user.displayName}`);
      void navigate(next, { replace: true });
    } catch (error) {
      setCode('');
      setLocalError(
        error instanceof ApiError && error.status === 401
          ? mode === 'code'
            ? "That code didn't match. Codes change every 30 seconds, so use the current one."
            : "That recovery code didn't match, or it was already used."
          : errorMessage(error),
      );
    }
  }

  function onSubmit(event: FormEvent) {
    event.preventDefault();
    void submit();
  }

  return (
    <form onSubmit={onSubmit} noValidate className="flex flex-col gap-5">
      {mode === 'code' ? (
        <Field label="Authentication code" required error={localError ?? undefined}>
          <CodeInput
            value={code}
            onValueChange={setCode}
            onComplete={(value) => void submit(value)}
            disabled={verify.isPending}
            focusOnMount
          />
        </Field>
      ) : (
        <Field
          label="Recovery code"
          required
          helper="Each recovery code works once."
          error={localError ?? undefined}
        >
          <Input
            value={recoveryCode}
            onChange={(e) => setRecoveryCode(e.target.value)}
            autoComplete="one-time-code"
            spellCheck={false}
            ref={focusInput}
          />
        </Field>
      )}

      {verify.isError && !localError && <Notice tone="error">{errorMessage(verify.error)}</Notice>}

      <Button type="submit" loading={verify.isPending} className="w-full">
        Verify and log in
      </Button>

      <div className="flex flex-wrap justify-between gap-3 text-sm">
        <button
          type="button"
          className="content-link"
          onClick={() => {
            setMode(mode === 'code' ? 'recovery' : 'code');
            setLocalError(null);
          }}
        >
          {mode === 'code' ? 'Use a recovery code instead' : 'Use the authenticator app'}
        </button>
        <Link
          to={`/login?next=${encodeURIComponent(next)}`}
          className="text-ink-muted hover:text-ink"
        >
          Back to login
        </Link>
      </div>
    </form>
  );
}
