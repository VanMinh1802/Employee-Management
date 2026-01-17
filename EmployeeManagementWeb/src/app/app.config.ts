import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';

import {routes} from './app.routes';

//import HttpClient
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';

import { provideClientHydration, withEventReplay, withHttpTransferCacheOptions } from '@angular/platform-browser';

import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { providePrimeNG } from 'primeng/config';
import Aura from '@primeuix/themes/aura'; // Chọn theme Aura (mặc định đẹp)
import { jwtInterceptor } from './interceptors/jwt.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes), 
    provideClientHydration(
      withEventReplay(),
      withHttpTransferCacheOptions({
        includeHeaders: ['X-Pagination']
      })
    ),
    provideHttpClient(withFetch(),withInterceptors([jwtInterceptor])),
    provideAnimationsAsync(),
    providePrimeNG({ 
        theme: {
            preset: Aura // Kích hoạt theme Aura
        }
    })
  ]
};
