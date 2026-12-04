import { AuthLayout } from '@/features/auth/AuthLayout';
import { LoginForm } from '@/features/auth/LoginForm';
import { RegisterForm } from '@/features/auth/RegisterForm';
import { TwoFactorForm } from '@/features/auth/TwoFactorForm';

export function LoginPage() {
  return (
    <AuthLayout title="Log in" intro="Your worlds are where you left them.">
      <LoginForm />
    </AuthLayout>
  );
}

export function RegisterPage() {
  return (
    <AuthLayout
      title="Create an account"
      intro="New worlds start private. Nobody sees them until you make them public."
    >
      <RegisterForm />
    </AuthLayout>
  );
}

export function TwoFactorPage() {
  return (
    <AuthLayout
      title="Two-step check"
      intro="Open your authenticator app and enter the 6-digit code for Dreamweaver."
    >
      <TwoFactorForm />
    </AuthLayout>
  );
}
