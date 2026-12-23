import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DayForecast, Forecast, WeatherService } from '../weather.service';

const DAY_NAMES = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

@Component({
  selector: 'app-forecast',
  imports: [FormsModule],
  template: `
    <nav class="navbar navbar-expand-lg bg-darkk">
      <div class="container">
        <a class="navbar-brand d-flex justify-content-center align-items-center m-0" href="#">
          <img src="image/logo.png" alt="weather-logo" />
          <div class="ms-3 logo-caption d-flex flex-column">
            <h1 class="m-0">Weather</h1>
            <span>tagline goes here</span>
          </div>
        </a>
        <button
          class="navbar-toggler"
          type="button"
          data-bs-toggle="collapse"
          data-bs-target="#navbarSupportedContent"
          aria-controls="navbarSupportedContent"
          aria-expanded="false"
          aria-label="Toggle navigation"
        >
          <span class="navbar-toggler-icon"></span>
        </button>
        <div class="collapse navbar-collapse" id="navbarSupportedContent">
          <ul class="navbar-nav mb-2 mb-lg-0 ms-auto justify-content-around">
            <li class="nav-item"><a class="nav-link active" aria-current="page" href="#">Home</a></li>
            <li class="nav-item"><a class="nav-link" href="#">News</a></li>
            <li class="nav-item"><a class="nav-link" href="#">Live cameras</a></li>
            <li class="nav-item"><a class="nav-link" href="#">Photos</a></li>
            <li class="nav-item"><a class="nav-link" href="#">Contact</a></li>
          </ul>
        </div>
      </div>
    </nav>

    <main>
      <section id="bg">
        <div class="container">
          <div class="position-relative">
            <input
              type="text"
              class="form-control ms-1 rounded-5 py-3 bg-darkk"
              placeholder="Find your location..."
              [ngModel]="query()"
              (ngModelChange)="query.set($event)"
              (keyup.enter)="find()"
            />
            <button class="btnSearch border-0 rounded-5 position-absolute" (click)="find()">Find</button>
          </div>
          @if (error()) {
            <p class="text-light mt-3" role="status">{{ error() }}</p>
          }
        </div>
      </section>

      <section id="cards" class="bg-darkk">
        <div class="container">
          <div class="test d-flex flex-column flex-lg-row mx-auto">
            @if (forecast(); as data) {
              <div class="text-light col-lg-4">
                <div class="bg-title text-light text-opacity-50 d-flex justify-content-between pt-2 pb-0 px-2">
                  <p>{{ dayName(data.localTime) }}</p>
                  <p>{{ dayNumber(data.localTime) }}{{ monthName(data.localTime) }}</p>
                </div>
                <div class="bg-bodyy px-3 py-4">
                  <div class="text-light text-opacity-50">
                    <p id="vip">{{ data.place }}</p>
                  </div>
                  <div class="d-flex flex-lg-column justify-content-around align-items-lg-start">
                    <p id="big">{{ round(data.current.tempC) }}<sup>o</sup>C</p>
                    <img [src]="iconUrl(data.current.icon)" alt="sun" class="image-width" />
                  </div>
                  <div>
                    <span class="vip-span">{{ data.current.condition }}</span>
                  </div>
                  <div class="d-flex text-light text-opacity-50 mt-3">
                    <div>
                      <img src="image/icon-umberella.png" alt="" />
                      <span>{{ data.current.humidity }}%</span>
                    </div>
                    <div class="ms-4">
                      <img src="image/icon-wind.png" alt="" />
                      <span>{{ round(data.current.windKph) }}km/h</span>
                    </div>
                    <div class="ms-4">
                      <img src="image/icon-compass.png" alt="" />
                      <span>East</span>
                    </div>
                  </div>
                </div>
              </div>

              @for (day of data.days.slice(1, 3); track day.date; let i = $index) {
                <div class="text-center next-card col-lg-4">
                  <!-- the original gives the second card its own pair of classes and the third the
                       other pair; that difference is what makes the two panels read as separate -->
                  <div class="text-light text-opacity-50 py-1"
                       [class.vip-bg-title]="i === 0" [class.bg-title]="i !== 0">
                    <p>{{ dayName(day.date + ' 00:00') }}</p>
                  </div>
                  <div class="py-5" [class.vip-bg-bodyy]="i === 0" [class.bg-bodyy]="i !== 0">
                    <img [src]="iconUrl(day.icon)" alt="sun" />
                    <div class="mt-2">
                      <p class="text-light" id="vip-p">{{ round(day.maxC) }}<sup>o</sup>C</p>
                      <span class="text-light opacity-50">{{ round(day.minC) }}<sup>o</sup></span>
                    </div>
                    <div class="mt-3">
                      <span class="vip-span">{{ day.condition }}</span>
                    </div>
                  </div>
                </div>
              }
            }
          </div>
        </div>
      </section>
    </main>

    <footer class="vip-bg-bodyy py-5">
      <div class="container">
        <div class="d-flex flex-column flex-lg-row justify-content-between">
          <div class="position-relative col-lg-8">
            <input
              type="email"
              class="form-control ms-1 rounded-5 py-3 bg-darkk"
              placeholder="Enter your email to subscribe..."
              [ngModel]="subscriberEmail()"
              (ngModelChange)="subscriberEmail.set($event)"
              (keyup.enter)="subscribe()"
            />
            <button class="btnSubscribe border-0 rounded-5 position-absolute" (click)="subscribe()">Subscribe</button>
            @if (subscribeNotice()) {
              <p class="text-light mt-3 mb-0" role="status">{{ subscribeNotice() }}</p>
            }
          </div>
          <div class="mt-4 col-lg-3 mt-lg-0">
            <ul class="list-unstyled d-flex">
              <li class="d-flex justify-content-center align-items-center ms-1"><i class="fa-brands fa-facebook-f"><a href=""></a></i></li>
              <li class="d-flex justify-content-center align-items-center ms-2"><i class="fa-brands fa-twitter"><a href=""></a></i></li>
              <li class="d-flex justify-content-center align-items-center ms-2"><i class="fa-brands fa-google-plus-g"><a href=""></a></i></li>
              <li class="d-flex justify-content-center align-items-center ms-2"><i class="fa-brands fa-pinterest"><a href=""></a></i></li>
            </ul>
          </div>
        </div>
        <div>
          <p class="text-light opacity-50 ms-lg-2 mt-lg-4">
            Copyright 2014 Company name. Designed by Themezy. All rights reserved
          </p>
        </div>
      </div>
    </footer>
  `,
})
export class ForecastPage implements OnInit {
  readonly query = signal('');
  readonly forecast = signal<Forecast | null>(null);
  readonly error = signal('');
  readonly subscriberEmail = signal('');
  readonly subscribeNotice = signal('');

  private readonly api = inject(WeatherService);

  ngOnInit(): void {
    // The page has always started with the visitor's own place, falling back to Cairo when the
    // browser will not say where it is.
    if (!navigator.geolocation) {
      void this.show('Cairo');
      return;
    }
    navigator.geolocation.getCurrentPosition(
      (position) => void this.show(`${position.coords.latitude},${position.coords.longitude}`),
      () => void this.show('Cairo'),
      { timeout: 8000 },
    );
  }

  async subscribe(): Promise<void> {
    const email = this.subscriberEmail().trim();
    if (!/^[^\s@]+@[^\s@]+\.[A-Za-z]{2,}$/.test(email)) {
      this.subscribeNotice.set('Enter a valid email address.');
      return;
    }
    try {
      const answer = await this.api.subscribe(email);
      this.subscriberEmail.set('');
      this.subscribeNotice.set(answer.alreadySubscribed ? 'You are already on the list - thank you!' : 'Thanks for subscribing!');
    } catch {
      this.subscribeNotice.set('The subscription could not be saved. Try again.');
    }
  }

  find(): void {
    const place = this.query().trim();
    if (place) void this.show(place);
  }

  round(value: number): number {
    return Math.round(value);
  }

  iconUrl(icon: string): string {
    return icon.startsWith('//') ? `https:${icon}` : icon;
  }

  dayName(local: string): string {
    const date = new Date(local.replace(' ', 'T'));
    return Number.isNaN(date.getTime()) ? '' : DAY_NAMES[date.getDay()];
  }

  dayNumber(local: string): string {
    const date = new Date(local.replace(' ', 'T'));
    return Number.isNaN(date.getTime()) ? '' : String(date.getDate());
  }

  monthName(local: string): string {
    const date = new Date(local.replace(' ', 'T'));
    return Number.isNaN(date.getTime()) ? '' : MONTH_NAMES[date.getMonth()];
  }

  private async show(place: string): Promise<void> {
    this.error.set('');
    try {
      this.forecast.set(await this.api.forecast(place));
    } catch {
      this.forecast.set(null);
      this.error.set('No forecast for that place. Check the spelling, or try a nearby city.');
    }
  }
}
