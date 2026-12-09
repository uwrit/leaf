/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

// Redux 5 marks createStore deprecated to steer new apps to Redux Toolkit; legacy_createStore
// is the same function without the deprecation notice.
import { applyMiddleware, legacy_createStore as createStore, Reducer } from 'redux';
import { thunk as thunkMiddleware } from 'redux-thunk';
// The development-only variant connects to the Redux DevTools browser extension in
// development builds only: the store holds patient data.
import { composeWithDevToolsDevelopmentOnly } from '@redux-devtools/extension';
import rootReducer from '../reducers/rootReducer';
import { AppState } from '../models/state/AppState';

export default function configureStore(preloadedState: any) {
    return createStore(
        // Redux 5 types the preloaded state from each reducer's action type and rejects the
        // cohort reducer's (its actions carry a required id). Nothing is preloaded, so use AppState.
        rootReducer as Reducer<AppState>,
        /* preloadedState, */
        composeWithDevToolsDevelopmentOnly(
            applyMiddleware(
                thunkMiddleware
            )
        )
    )
};