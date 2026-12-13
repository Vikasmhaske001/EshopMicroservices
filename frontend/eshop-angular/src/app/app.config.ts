import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, ErrorHandler, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';

import { GlobalErrorHandler } from '@core/global-error-handler';
import { authInterceptor } from '@core/http/auth.interceptor';
import { errorInterceptor } from '@core/http/error.interceptor';
import { refreshInterceptor } from '@core/http/refresh.interceptor';

import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // Order matters: errorInterceptor sits outermost so it's the final consumer of any error
    // that survives auth/refresh handling; refreshInterceptor sits closest to the backend so its
    // internal next() calls for a retry go straight through without re-attaching headers via
    // authInterceptor a second time.
    provideHttpClient(withInterceptors([errorInterceptor, authInterceptor, refreshInterceptor])),
    { provide: ErrorHandler, useClass: GlobalErrorHandler }
  ]
};
