// Every non-2xx response is turned into an ApiError (parsed from RFC 9457 ProblemDetails).

export type FieldErrors = Record<string, string[]>;

export class ApiError extends Error {
  readonly status: number;
  readonly title: string;
  readonly detail: string | undefined;
  readonly fieldErrors: FieldErrors;

  constructor(status: number, title: string, detail?: string, fieldErrors: FieldErrors = {}) {
    super(detail ?? title);
    this.name = 'ApiError';
    this.status = status;
    this.title = title;
    this.detail = detail;
    this.fieldErrors = fieldErrors;
  }

  /** The most useful single sentence for a toast or an inline message. */
  get summary(): string {
    return this.detail ?? this.title;
  }
}

interface ProblemBody {
  title?: unknown;
  detail?: unknown;
  errors?: unknown;
}

function isFieldErrors(value: unknown): value is FieldErrors {
  return (
    typeof value === 'object' &&
    value !== null &&
    Object.values(value).every(
      (messages) => Array.isArray(messages) && messages.every((m) => typeof m === 'string'),
    )
  );
}

export async function toApiError(response: Response): Promise<ApiError> {
  let body: ProblemBody = {};
  try {
    body = (await response.json()) as ProblemBody;
  } catch {
    // Not JSON (e.g. a proxy error page). Fall back to the status text.
  }
  const title =
    typeof body.title === 'string' ? body.title : response.statusText || 'Request failed';
  const detail = typeof body.detail === 'string' ? body.detail : undefined;
  const fieldErrors = isFieldErrors(body.errors) ? body.errors : {};
  return new ApiError(response.status, title, detail, fieldErrors);
}

/** For errors that never reached the API (offline, DNS, CORS). */
export function networkError(): ApiError {
  return new ApiError(0, 'Network error', 'Could not reach the server. Check your connection.');
}

export function isApiError(error: unknown): error is ApiError {
  return error instanceof ApiError;
}

export function errorMessage(error: unknown): string {
  if (isApiError(error)) return error.summary;
  return 'Something went wrong. Try again.';
}
