# Weather

A three-day forecast page: a search box, today's conditions and the next two days.

The page used to call the weather service straight from the browser with the key written into
`js/main.js`, so the key shipped in every copy of the page and in the repository. It now calls this
project's own API, which holds the key on the server and caches each place for ten minutes.

## One deliberate difference from the original page

The original printed the API's raw value, so a temperature read `21.5` and the wind `18km/h` came
out with decimals whenever the service sent them. This page rounds temperatures and wind to whole
numbers (`round()` in `web/src/app/pages/forecast.page.ts`). That is deliberate, not a bug: a
forecast page reads `22` rather than `21.5`. Do not "restore" the decimals.

## What is here

| Path | What it is |
| --- | --- |
| `api/` | ASP.NET Core (.NET 11) API: `GET /api/weather?q=<place or lat,lon>`, `GET /api/health`. |
| `web/` | Angular 22 app: the same header, search box, three cards and footer, with the original styles. |
| `index.html`, `contact.html`, `js/`, `css/`, `image/`, `webfonts/` | The original static pages, kept for reference. The app does not use them. |

## API

The key is read from `WEATHERAPI_KEY` and never leaves the server. Each place is cached for ten
minutes in a `Cache` table, so a page that asks on every keystroke costs one upstream call per place
per ten minutes; if the weather service refuses or is down, the last forecast we have is served rather
than an empty page. A missing `q` is a 400 problem document, an unknown place a 404.

## Running it

```bash
cd api
WEATHERAPI_KEY=... dotnet run            # http://localhost:5080/api/health

cd web
npm install                              # sass is pinned to ^1.108.2: the Angular build's vite peer refuses 2.x
npm start                                # http://localhost:4500
```

## Deploying

`render.yaml` creates the API (Docker) and the web build (static site) on Render's free plan. The
database is Neon's free tier, set as `DATABASE_URL` in the service's Environment tab, because a Render
workspace holds only one active free Postgres. Set `WEATHERAPI_KEY` and `CORS_ORIGINS` there too.
