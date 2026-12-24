import { isDevMode } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { AppComponent } from './app/app.component';
import { routes } from './app/app.routes';
import { authInterceptor } from './app/services/auth.service';

bootstrapApplication(AppComponent, {
  providers: [provideRouter(routes), provideHttpClient(withInterceptors([authInterceptor]))]
}).then(()=>{
  if(!isDevMode()&&'serviceWorker' in navigator&&window.isSecureContext) navigator.serviceWorker.register('/sw.js').catch(err=>console.warn('App shell registration failed',err));
}).catch(console.error);
