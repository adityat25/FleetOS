import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';

interface Result<T> {
  success: boolean;
  status: number;
  message: string;
  data: T;
}

export interface Page<T> {
  items: readonly T[];
  pageNumber: number;
  pageSize: number;
  totalRecords: number;
  totalPages: number;
}

@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);

  get<T>(endpoint: string, params: Record<string, string | number> = {}): Observable<T> {
    return this.http.get<T>('/api/' + endpoint, { params });
  }

  result<T>(
    endpoint: string,
    params: Record<string, string | number | boolean> = {},
  ): Observable<T> {
    return this.http
      .get<Result<T>>('/api/' + endpoint, { params })
      .pipe(map((response) => response.data));
  }

  page<T>(
    endpoint: string,
    pageNumber: number,
    pageSize: number,
    params: Record<string, string | number | boolean> = {},
  ): Observable<Page<T>> {
    return this.result<Page<T>>(endpoint, { ...params, pageNumber, pageSize });
  }

  send<T>(method: 'POST' | 'PUT' | 'DELETE', endpoint: string, body?: unknown): Observable<T> {
    return this.http.request<T>(method, '/api/' + endpoint, { body });
  }

  sendJsonString(endpoint: string, value: string): Observable<string> {
    return this.http
      .post('/api/' + endpoint, JSON.stringify(value), {
        headers: { 'Content-Type': 'application/json' },
        responseType: 'text',
        observe: 'response',
      })
      .pipe(
        map((response) => {
          const text = response.body ?? '';
          if (!text || !response.headers.get('Content-Type')?.includes('application/json'))
            return text;
          const json: unknown = JSON.parse(text);
          return typeof json === 'string' ? json : '';
        }),
      );
  }
}

export interface ApiError {
  message: string;
  fields: Readonly<Record<string, readonly string[]>>;
}

export function readError(
  error: unknown,
  fallback = 'Something went wrong. Please try again.',
): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { message: error instanceof Error ? error.message : fallback, fields: {} };
  }
  const body = error.error as {
    message?: string;
    errors?: string[] | Record<string, string[]>;
  } | null;
  const fields =
    body?.errors && !Array.isArray(body.errors)
      ? Object.fromEntries(
          Object.entries(body.errors).map(([key, value]) => [
            key.split('.').at(-1)!.toLowerCase(),
            value,
          ]),
        )
      : {};
  const message =
    error.status === 0
      ? 'FleetOS is unreachable. Check your connection and try again.'
      : error.status === 403
        ? 'Your account does not have permission for this action.'
        : error.status === 429
          ? 'Too many requests. Wait a minute and try again.'
          : error.status >= 500
            ? 'The server could not complete the request. Please try again.'
            : body?.message ||
              (Array.isArray(body?.errors) ? body.errors.join(' ') : '') ||
              (Object.keys(fields).length
                ? 'Check the highlighted fields and try again.'
                : fallback);
  return { message, fields };
}

export function missingRecord(error: unknown): boolean {
  return (
    error instanceof HttpErrorResponse &&
    (error.status === 404 || (error.status === 400 && /not found/i.test(readError(error).message)))
  );
}
