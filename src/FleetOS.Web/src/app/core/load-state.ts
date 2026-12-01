import { catchError, map, Observable, of, startWith } from 'rxjs';
import { readError } from './api';

export type Load<T> =
  | { state: 'loading' }
  | { state: 'ready'; data: T }
  | { state: 'error'; error: string; cause: unknown };

export function load<T>(request: Observable<T>): Observable<Load<T>> {
  return request.pipe(
    map((data) => ({ state: 'ready' as const, data })),
    catchError((cause: unknown) =>
      of({ state: 'error' as const, error: readError(cause).message, cause }),
    ),
    startWith({ state: 'loading' as const }),
  );
}
