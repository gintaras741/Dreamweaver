import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useNavigate, useSearchParams } from 'react-router';

import { ApiError, errorMessage, isApiError } from '@/api/errors';
import { usePostApiAuthLogin } from '@/api/generated/endpoints/auth/auth';
import { Button, Field, Input, Notice, PasswordInput, toast } from '@/components/ui';
import { applyServerErrors } from '@/lib/forms';
import { safeNext } from '@/lib/safe-next';

import { useAuth } from './auth-context';
import { loginSchema, type LoginValues } from './schemas';

function loginErrorMessage(error: unknown): string {
  if (isApiError(error) && error.status === 429) {
    return 'Too many attempts. Wait a minute and try again.';
  }
  return errorMessage(error);
}

export function LoginForm() {
  const { signIn } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const next = safeNext(params.get('next'));
  const login = usePostApiAuthLogin<ApiError>();

  const {
    register,
    handleSubmit,
    setError,
    setFocus,
    formState: { errors },
  } = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  });

  // The form is the only thing on the page, so start typing straight away.
  useEffect(() => setFocus('email'), [setFocus]);

  const onSubmit = handleSubmit(async (values) => {
    try {
      const result = await login.mutateAsync({ data: values });
      if (result.requiresTwoFactor && result.challengeToken) {
        void navigate(`/login/2fa?next=${encodeURIComponent(next)}`, {
          state: { challengeToken: result.challengeToken },
        });
        return;
      }
      if (result.accessToken && result.user) {
        signIn(result.accessToken, result.user);
        toast.success(`Welcome back, ${result.user.displayName}`);
        void navigate(next, { replace: true });
      }
    } catch (error) {
      applyServerErrors(error, setError, ['email', 'password']);
    }
  });

  const generalError =
    login.isError && !Object.keys(login.error.fieldErrors).length ? login.error : null;

  return (
    <form onSubmit={onSubmit} noValidate className="flex flex-col gap-5">
      {generalError && <Notice tone="error">{loginErrorMessage(generalError)}</Notice>}

      <Field label="Email" required error={errors.email?.message}>
        <Input type="email" autoComplete="email" {...register('email')} />
      </Field>

      <Field label="Password" required error={errors.password?.message}>
        <PasswordInput autoComplete="current-password" {...register('password')} />
      </Field>

      <Button type="submit" loading={login.isPending} className="mt-1 w-full">
        Log in
      </Button>

      <p className="text-sm text-ink-muted">
        New here?{' '}
        <Link
          to={`/register${params.size ? `?${params.toString()}` : ''}`}
          className="content-link"
        >
          Create an account
        </Link>
      </p>
    </form>
  );
}
