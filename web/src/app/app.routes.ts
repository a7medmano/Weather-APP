import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'Weather',
    loadComponent: () => import('./pages/forecast.page').then((m) => m.ForecastPage),
  },
  { path: '**', redirectTo: '' },
];
