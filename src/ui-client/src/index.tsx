/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import React from 'react';
import { createRoot } from 'react-dom/client';
import Root from './containers/Root';
import './index.css';
import './styles/custom.css';
import './styles/fonts.css';
import './styles/bootstrap.min.css';
import './styles/LeafButton.css';
import './styles/LeafDropdown.css';
import './styles/LeafInput.css';
import './styles/LeafModal.css';
import './styles/LeafProgressBar.css';

createRoot(document.getElementById('root') as HTMLElement).render(<Root />);
