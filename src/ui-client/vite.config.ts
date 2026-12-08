/* Copyright (c) 2026, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */

import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Replaces Create React App (react-scripts). Settings below keep CRA's behavior.
export default defineConfig({
    plugins: [ react() ],
    // Some older dependencies (e.g. react-paginate's UMD build) reference Node's
    // `global`, which webpack used to provide. Point it at the browser's globalThis.
    define: {
        global: 'globalThis'
    },
    server: {
        // CRA's dev server listened on all interfaces on port 3000; the UI
        // Docker image relies on that to be reachable from the host.
        host: true,
        port: 3000,
        strictPort: true,
        // Was "proxy" in package.json: forward API calls to a local Leaf API.
        proxy: {
            '/api': 'http://localhost:5001'
        }
    },
    preview: {
        port: 3000
    },
    build: {
        // Vite 8 defaults to browsers from 2023 onward (Chrome 111, Safari 16.4).
        // CRA supported much older browsers, and hospital workstations can lag,
        // so target the oldest browsers that run ES modules (Vite's former default).
        target: [ 'es2020', 'chrome87', 'edge88', 'firefox78', 'safari14' ],
        // CRA wrote the production build to build/ (not Vite's default dist/).
        outDir: 'build',
        // CRA emitted source maps for production builds by default.
        sourcemap: true
    }
});
