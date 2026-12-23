import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../environments/environment';

export interface DayForecast {
  date: string;
  maxC: number;
  minC: number;
  condition: string;
  icon: string;
}

export interface Forecast {
  cached: boolean;
  place: string;
  region: string;
  country: string;
  localTime: string;
  current: { tempC: number; condition: string; icon: string; feelsLikeC: number; humidity: number; windKph: number };
  days: DayForecast[];
}

/** The page's only network call. The weather service key lives on the server behind this. */
@Injectable({ providedIn: 'root' })
export class WeatherService {
  constructor(private readonly http: HttpClient) {}

  subscribe(email: string): Promise<{ alreadySubscribed: boolean }> {
    return firstValueFrom(
      this.http.post<{ alreadySubscribed: boolean }>(`${environment.apiUrl}/api/subscribe`, { email }),
    );
  }

  forecast(query: string): Promise<Forecast> {
    return firstValueFrom(
      this.http.get<Forecast>(`${environment.apiUrl}/api/weather?q=${encodeURIComponent(query)}`),
    );
  }
}
