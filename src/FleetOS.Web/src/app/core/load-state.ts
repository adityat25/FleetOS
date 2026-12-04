import { linkedSignal, Signal } from '@angular/core';
import { catchError, map, Observable, of, startWith } from 'rxjs';
import { readError } from './api';
import type { Load } from './models/load-state.model';

export function load<T>(request: Observable<T>): Observable<Load<T>> {
  return request.pipe(
    map((data) => ({ state: 'ready' as const, data })),
    catchError((cause: unknown) =>
      of({ state: 'error' as const, error: readError(cause).message, cause }),
    ),
    startWith({ state: 'loading' as const }),
  );
}

export function retainWhileLoading<T>(state: Signal<Load<T> | null | undefined>): Signal<T | undefined> {
  return linkedSignal<Load<T> | null | undefined, T | undefined>({
    source: state,
    computation: (current, previous) => {
      if (current?.state === 'ready') return current.data;
      return current?.state === 'loading' ? previous?.value : undefined;
    },
  });
}
