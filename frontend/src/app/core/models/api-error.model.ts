export interface ApiProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export function extractApiErrorMessage(err: unknown, fallback = 'An unexpected error occurred.'): string {
  if (typeof err === 'string' && err.trim().length > 0) {
    return err;
  }
  if (err && typeof err === 'object') {
    const record = err as { error?: ApiProblemDetails | string; message?: string };
    if (record.error && typeof record.error === 'object') {
      const problem = record.error;
      if (problem.errors) {
        const messages = Object.values(problem.errors).flat().filter(Boolean);
        if (messages.length > 0) {
          return messages.join(' ');
        }
      }
      if (problem.detail) {
        return problem.detail;
      }
      if (problem.title) {
        return problem.title;
      }
    }
    if (typeof record.error === 'string' && record.error.trim().length > 0) {
      return record.error;
    }
    if (record.message) {
      return record.message;
    }
  }
  return fallback;
}
