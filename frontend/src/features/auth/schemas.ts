import { z } from 'zod';

// Mirrors the server rules (AuthValidators.cs), so most mistakes are caught before a request.

export const loginSchema = z.object({
  email: z
    .string()
    .trim()
    .min(1, 'Enter your email address.')
    .pipe(z.email('Enter a valid email address.')),
  password: z.string().min(1, 'Enter your password.'),
});
export type LoginValues = z.infer<typeof loginSchema>;

export const registerSchema = z.object({
  displayName: z
    .string()
    .trim()
    .min(2, 'Use at least 2 characters.')
    .max(50, 'Use at most 50 characters.'),
  email: z
    .string()
    .trim()
    .min(1, 'Enter your email address.')
    .pipe(z.email('Enter a valid email address.')),
  password: z
    .string()
    .min(8, 'Use at least 8 characters.')
    .max(128, 'Use at most 128 characters.')
    .regex(/\p{L}/u, 'Include at least one letter.')
    .regex(/\d/, 'Include at least one number.'),
});
export type RegisterValues = z.infer<typeof registerSchema>;
