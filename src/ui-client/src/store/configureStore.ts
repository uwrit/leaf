/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import { applyMiddleware, createStore } from 'redux';
import thunkMiddleware from 'redux-thunk';
// The development-only variant connects to the Redux DevTools browser extension in
// development builds only: the store holds patient data.
import { composeWithDevToolsDevelopmentOnly } from '@redux-devtools/extension';
import rootReducer from '../reducers/rootReducer';

export default function configureStore(preloadedState: any) {
    return createStore(
        rootReducer,
        /* preloadedState, */
        composeWithDevToolsDevelopmentOnly(
            applyMiddleware(
                thunkMiddleware
            )
        )
    )
};