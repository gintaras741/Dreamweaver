import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useNavigate, useSearchParams } from 'react-router';

import { ApiError, errorMessage, isApiError } from '@/api/errors';
import { usePostApiAuthRegister } from '@/api/generated/endpoints/auth/auth';
import { Button, Field, Input, Notice, PasswordInput, toast } from '@/components/ui';
import { applyServerErrors } from '@/lib/forms';
import { safeNext } from '@/lib/safe-next';

import { useAuth } from './auth-context';
import { registerSchema, type RegisterValues } from './schemas';

export function RegisterForm() {
  const { signIn } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const next = safeNext(params.get('next'));
  const registerUser = usePostApiAuthRegister<ApiError>();

  const {
    register,
    handleSubmit,
    setError,
    setFocus,
    formState: { errors },
  } = useForm<RegisterValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: { displayName: '', email: '', password: '' },
  });

  useEffect(() => setFocus('displayName'), [setFocus]);

  const onSubmit = handleSubmit(async (values) => {
    try {
      const result = await registerUser.mutateAsync({ data: values });
      signIn(result.accessToken, result.user);
      toast.success('Account created', `Welcome to Dreamweaver, ${result.user.displayName}.`);
      void navigate(next, { replace: true });
    } catch (error) {
      applyServerErrors(error, setError, ['displayName', 'email', 'password'], 'email');
    }
  });

  const error = registerUser.error;
  const showGeneral = error && !(error.status === 409) && !Object.keys(error.fieldErrors).length;

  return (
    <form onSubmit={onSubmit} noValidate className="flex flex-col gap-5">
      {showGeneral && (
        <Notice tone="error">
          {isApiError(error) && error.status === 429
            ? 'Too many attempts. Wait a minute and try again.'
            : errorMessage(error)}
        </Notice>
      )}

      <Field
        label="Display name"
        required
        helper="Shown on your public worlds."
        error={errors.displayName?.message}
      >
        <Input autoComplete="nickname" {...register('displayName')} />
      </Field>

      <Field label="Email" required error={errors.email?.message}>
        <Input type="email" autoComplete="email" {...register('email')} />
      </Field>

      <Field
        label="Password"
        required
        helper="At least 8 characters, with a letter and a number."
        error={errors.password?.message}
      >
        <PasswordInput autoComplete="new-password" {...register('password')} />
      </Field>

      <Button type="submit" loading={registerUser.isPending} className="mt-1 w-full">
        Create account
      </Button>

      <p className="text-sm text-ink-muted">
        Already have an account?{' '}
        <Link to={`/login${params.size ? `?${params.toString()}` : ''}`} className="content-link">
          Log in
        </Link>
      </p>
    </form>
  );
}
