# StackVeil frontend

The admin dashboard is a React 18 + strict TypeScript SPA built with Vite. Its interface uses Tailwind utility support alongside the StackVeil dark-violet design system in `src/index.css`.

## Run locally

1. Install Node.js 20.19+ or 22.12+ and npm.
2. From this directory, copy `.env.example` to `.env.local`.
3. Keep `VITE_DEMO_MODE=true` for a local walkthrough, then run `npm install` and `npm run dev`.
4. Demo sign-in accepts any valid email and password. Demo mutations are held in memory and reset on reload.

To use the API instead, set `VITE_DEMO_MODE=false`, set `VITE_API_BASE_URL` to the backend `/api` URL, and run the backend using the instructions in `../backend/README.md`. The API must allow the exact frontend origin in `Cors:AllowedOrigins`. Seed credentials are configured only on the backend; do not put real credentials in frontend environment files.

`npm run build` performs the TypeScript project build and creates optimized route-level chunks. `npm run typecheck` runs TypeScript without producing output.

## Authentication and access

Live mode keeps the access token in memory and relies on the backend's HttpOnly refresh cookie. It does not persist bearer tokens in local storage. API requests include credentials, and expired access tokens are refreshed once before retrying. The backend remains the authorization boundary; the frontend additionally filters navigation and guards pages using the user's returned permissions.

Password recovery intentionally directs users to an administrator until an email provider and reset flow are configured on the backend.

The original brief named React Router 6. The app uses the patched React Router 7 release instead because the v6 dependency audit reported high-severity vulnerabilities; the current declarative routing APIs are compatible with this app.
