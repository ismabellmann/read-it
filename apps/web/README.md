# Web application

The React + TypeScript + Vite app is the read-it PWA shell. It intentionally does not import EPUBs, contact the API, or store book data yet.

From the repository root:

```sh
npm --prefix apps/web ci
npm --prefix apps/web run dev
npm --prefix apps/web test
npm --prefix apps/web run build
```

The development server proxies `/api` to the API at `http://localhost:5033`. A production build is written to the API project's ignored `wwwroot/` directory so one ASP.NET Core host serves the PWA and API from the same origin. The service worker caches only the static shell and hashed static assets; it never caches `/api/` responses.

See [the Slice 2 architecture](../../docs/architecture.md) for API, database-provider, migration, and test workflows.
