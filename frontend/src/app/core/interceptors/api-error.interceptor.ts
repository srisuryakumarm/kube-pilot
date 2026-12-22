import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { extractApiErrorMessage } from '../models/api-error.model';

export const apiErrorInterceptor: HttpInterceptorFn = (req, next) =>
  next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        if (error.status === 0) {
          return throwError(() => new Error('Unable to reach the KubePilot API. Ensure the backend service is running.'));
        }
        const message = extractApiErrorMessage(error, `Request failed with status ${error.status}.`);
        return throwError(() => new Error(message));
      }
      return throwError(() => error);
    })
  );
