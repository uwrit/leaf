/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import React from 'react';
import { createRoot } from 'react-dom/client';
import { Global as RechartsGlobal } from 'recharts';
import Root from './containers/Root';
import './index.css';
import './styles/custom.css';
import './styles/fonts.css';
import 'bootstrap/dist/css/bootstrap.min.css';
import './styles/bootstrap-compat.css';
import './styles/LeafButton.css';
import './styles/LeafDropdown.css';
import './styles/LeafInput.css';
import './styles/LeafModal.css';
import './styles/LeafProgressBar.css';

/*
 * recharts 3 keeps each chart's state in its own Redux store and connects every one
 * to the Redux DevTools extension by default, production builds included. Chart data
 * can be patient level (Patient List sparklines), so keep the charts out of DevTools.
 */
RechartsGlobal.devToolsEnabled = false;

createRoot(document.getElementById('root') as HTMLElement).render(<Root />);
