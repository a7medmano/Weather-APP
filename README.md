# Weather

This branch holds the original static weather page: HTML, CSS, Bootstrap and vanilla JavaScript, calling the weather service straight from the browser.

The current version is an Angular 22 app with its own ASP.NET Core 11 API, which holds the key on the server and caches each place for ten minutes:

- App: https://weather-app-ng.onrender.com
- Code: https://github.com/a7medmano/Weather-APP/tree/angular-api

## Run this branch

Open `index.html`, or serve the folder (`python3 -m http.server`) and open it in a browser. The weather key that this page used to carry is still written into `js/main.js`, which is one of the reasons the app moved to an API; treat it as a key that is already public.

No tests on this branch; it is kept for reference.
