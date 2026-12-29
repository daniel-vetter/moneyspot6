import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, NEVER, throwError } from 'rxjs';

export function redirectToLogin(): void {
    window.location.href = '/api/Auth/Login';
}

/**
 * The login has expired: go to the login page. The request never completes, so that nothing goes on
 * (or reports an error) while the browser leaves the page.
 */
export const loginRedirectInterceptor: HttpInterceptorFn = (req, next) =>
    next(req).pipe(
        catchError((error: unknown) => {
            if (error instanceof HttpErrorResponse && error.status === 401) {
                redirectToLogin();
                return NEVER;
            }
            return throwError(() => error);
        }),
    );
