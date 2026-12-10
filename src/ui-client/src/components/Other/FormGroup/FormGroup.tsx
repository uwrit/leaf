/* Copyright (c) 2026, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */

import React from 'react';
import { FormGroup as BSFormGroup, FormGroupProps } from 'reactstrap';

/*
 * reactstrap 9's FormGroup marks a group with Bootstrap 5's mb-3 (margin-bottom: 1rem !important)
 * instead of Bootstrap 4's form-group class. Leaf's CSS lays out and spaces form groups through
 * .form-group, and !important would override it, so this keeps the reactstrap 8 markup:
 * form-group on a plain group, form-check alone on a check group. bootstrap-compat.css gives
 * .form-group the 1rem bottom margin Bootstrap 4 did.
 */
const FormGroup = (props: FormGroupProps) => {
    const { check, className } = props;
    return <BSFormGroup {...props} noMargin={true} className={check ? className : `${className ?? ''} form-group`.trim()} />;
};

export default FormGroup;
