/* Copyright (c) 2026, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */

/**
 * Resolves a path to a file in public/ (e.g. '/images/logos/apps/leaf.svg')
 * against the app's base URL. Replaces Create React App's
 * `process.env.PUBLIC_URL + path`. Absolute URLs (https://..., //host/...,
 * data:...) are returned unchanged, as they were with PUBLIC_URL = ''.
 */
export const publicUrl = (path: string): string => {
    if (/^([a-z][a-z\d+.-]*:|\/\/)/i.test(path)) {
        return path;
    }
    return import.meta.env.BASE_URL + path.replace(/^\/+/, '');
};
