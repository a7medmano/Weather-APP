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

## Rate limiting

`GET /api/weather` allows thirty requests a minute per address; `POST /api/subscribe` allows five in ten
minutes, because it writes a row. A refused request answers 429 with a `Retry-After` header and a
problem document, and it never reaches the weather service or the table. Two tests count that rather
than assert it: `The_forecast_endpoint_stops_after_thirty_requests_in_a_minute` checks that the refusal
also leaves the upstream call counter unchanged, and
`A_sixth_subscription_in_ten_minutes_is_refused_and_stores_nothing` checks the row count.

Both were wrong until 24 December 2026, in two different ways. The `weather` attribute sat on the
newsletter endpoint, so the one request that spends the weather service's daily allowance had no limit
at all; a probe of 32 rapid requests returned 200 and 404 and never a 429, and the gap was written down
as "the limiter does not trip" when the truth was "the limiter is on the wrong endpoint". Separately,
no refusal carried `Retry-After`, because nothing set it: the rejection status was configured and the
header was not. Both are fixed, and the tests above are the proof, including the run where the
attribute was removed again to confirm the test fails without it.

What is not covered. The partition key is the connection's address, so behind Render's proxy the limit
is per proxy unless the forwarded header is trusted; the live service is checked for that rather than
assumed. There is no separate shared ceiling across addresses. An earlier version configured a
`weather-ceiling` policy that no endpoint referenced, which is dead configuration and was removed
rather than left to look like protection.

### The bucket was shared by everyone

The first version keyed the limiter on the connection's address. Behind Cloudflare that address is
the edge, not the visitor, so every visitor shared one bucket: a 31-request burst from one machine
refused everyone else for a minute. A limit that breaks the site for real people is worse than no
limit at all, and the in-process test could not see it because every test request had the same
address. The key is now `CF-Connecting-IP` (the header the edge sets), with the first
`X-Forwarded-For` hop as the fallback, and
`One_caller_exhausting_the_limit_does_not_refuse_another` proves one caller's exhausted budget does
not refuse another. The cost of trusting an edge header is that a client which sets it can rotate it
for a fresh bucket; that is a cheaper problem than locking every visitor out.
