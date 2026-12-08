/* Copyright (c) 2026, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */

// ESLint flat config (replaces .eslintrc.js, which turned off nearly every rule).
// Starts from the recommended JavaScript and TypeScript rules. Rules that the
// existing code breaks are turned off below so `npm run lint` passes; every
// other recommended rule is enforced in CI. Re-enable those as code is cleaned up.

import { defineConfig, globalIgnores } from 'eslint/config';
import js from '@eslint/js';
import tseslint from 'typescript-eslint';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';

export default defineConfig(
    globalIgnores([ 'build/**', 'node_modules/**' ]),
    {
        files: [ 'src/**/*.{js,ts,tsx}' ],
        extends: [ js.configs.recommended, tseslint.configs.recommended ],
        languageOptions: {
            globals: globals.browser
        },
        linterOptions: {
            // Older disable comments predate this config; don't flag them.
            reportUnusedDisableDirectives: 'off'
        },
        plugins: {
            'react-hooks': reactHooks
        },
        rules: {
            'react-hooks/rules-of-hooks': 'error',
            'react-hooks/exhaustive-deps': 'warn',

            // Off: existing violations at the time of the Vite migration (count).
            '@typescript-eslint/no-explicit-any': 'off',        // 701
            '@typescript-eslint/no-unused-vars': 'off',         // 175
            'no-var': 'off',                                    // 63
            'prefer-const': 'off',                              // 25
            '@typescript-eslint/no-empty-object-type': 'off',   // 25
            'no-async-promise-executor': 'off',                 // 23
            'no-useless-assignment': 'off',                     // 21
            'no-case-declarations': 'off',                      // 6
            '@typescript-eslint/ban-ts-comment': 'off',         // 4
            'no-extra-boolean-cast': 'off',                     // 2
            'no-useless-escape': 'off'                          // 1
        }
    }
);
