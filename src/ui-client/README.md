# Leaf UI client

React + TypeScript single-page app for Leaf, built with [Vite](https://vite.dev/).

Requires Node.js 22.13 or later (CI and the Docker image use Node 24).

## Scripts

Run these from `src/ui-client`.

| Command | What it does |
|---|---|
| `npm ci` | Install the exact dependency versions in `package-lock.json`. |
| `npm start` | Start the dev server at http://localhost:3000. Requests to `/api` are proxied to a Leaf API at http://localhost:5001 (see `vite.config.ts`). |
| `npm run build` | Type-check with `tsc`, then write the production build to `build/`. |
| `npm run preview` | Serve the contents of `build/` locally to check a production build. |
| `npm run typecheck` | Type-check only. |
| `npm run lint` | Run ESLint (`eslint.config.mjs`). |

## Deploying

Copy the contents of `build/` to your web server. Bundled JavaScript and CSS are in `build/assets/`.

`public/styles/custom.css` is copied as-is to `build/styles/custom.css` and is not bundled, so a site can restyle Leaf by editing that file on the server. Images in `public/images` are copied to `build/images` in the same way.
