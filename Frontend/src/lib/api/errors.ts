import { isAxiosError } from "axios";

import type { ProblemDetails } from "@/types/api";

/**
 * Every failed API call is normalized into an ApiError, so views and TanStack Query
 * never have to dig through axios internals.
 */
export class ApiError extends Error {
  /** HTTP status; 0 when the server could not be reached. */
  readonly status: number;
  readonly code?: string;
  readonly traceId?: string;
  /** Validation messages keyed by camelCase field name (backend sends PascalCase). */
  readonly fieldErrors: Record<string, string>;

  constructor(
    message: string,
    options: {
      status: number;
      code?: string;
      traceId?: string;
      fieldErrors?: Record<string, string>;
    },
  ) {
    super(message);
    this.name = "ApiError";
    this.status = options.status;
    this.code = options.code;
    this.traceId = options.traceId;
    this.fieldErrors = options.fieldErrors ?? {};
  }

  get isNetworkError(): boolean {
    return this.status === 0;
  }

  get isClientError(): boolean {
    return this.status >= 400 && this.status < 500;
  }
}

/** "Request.CompanyName" -> "companyName" */
function toFieldName(key: string): string {
  const last = key.split(".").pop() ?? key;
  return last.charAt(0).toLowerCase() + last.slice(1);
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error;

  if (!isAxiosError(error)) {
    return new ApiError(error instanceof Error ? error.message : "Something went wrong.", {
      status: 0,
    });
  }

  if (!error.response) {
    const message =
      error.code === "ECONNABORTED" || error.code === "ETIMEDOUT"
        ? "The server took too long to respond. Please try again."
        : "Can't reach the server. Check your connection and try again.";
    return new ApiError(message, { status: 0, code: error.code });
  }

  const { status } = error.response;
  const problem = (error.response.data ?? {}) as ProblemDetails;

  const fieldErrors: Record<string, string> = {};
  const validationMessages: string[] = [];
  if (problem.errors && typeof problem.errors === "object") {
    for (const [key, messages] of Object.entries(problem.errors)) {
      const list = (Array.isArray(messages) ? messages : [String(messages)]).filter(Boolean);
      if (list.length) {
        fieldErrors[toFieldName(key)] = list[0]!;
        validationMessages.push(...list);
      }
    }
  }

  let message: string;
  if (validationMessages.length) {
    message = validationMessages.join(" ");
  } else if (status >= 500) {
    message = "Something went wrong on our side. Please try again in a moment.";
  } else if (status === 429) {
    message = "Too many requests. Please wait a moment and try again.";
  } else {
    message = problem.detail || problem.title || `Request failed (${status}).`;
  }

  return new ApiError(message, {
    status,
    code: problem.errorCode,
    traceId: problem.traceId,
    fieldErrors,
  });
}

export function getErrorMessage(error: unknown, fallback = "Something went wrong."): string {
  if (!error) return fallback;
  const apiError = toApiError(error);
  return apiError.message || fallback;
}
