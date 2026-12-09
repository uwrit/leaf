/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import { divIcon, LatLngExpression } from 'leaflet';
import React from 'react'
import { Marker } from 'react-leaflet';
import { CohortStateType } from '../../models/state/CohortState';

interface Props
{
    position: LatLngExpression,
    queryState: CohortStateType;
}

/*
 * The pulsing dot is a Leaflet div icon. react-leaflet 4 has no component that renders React
 * children into a marker icon (react-leaflet-div-icon only supports react-leaflet 1), so the
 * markup is the icon's HTML. One icon per state, so the marker only changes when the state does.
 */
const pulseIcon = (loaded: boolean) => {
    const classes = [ 'pulse-icon', (loaded ? 'pulse-icon-loaded' : '') ];
    return divIcon({ className: 'pulse-icon-wrapper', html: `<div class="${classes.join(' ')}"></div>` });
};
const icons = { loaded: pulseIcon(true), notLoaded: pulseIcon(false) };

export default class EndpointMarker extends React.PureComponent<Props> {
    public render() {
        const icon = this.props.queryState === CohortStateType.LOADED ? icons.loaded : icons.notLoaded;
        return <Marker icon={icon} position={this.props.position} />;
    }
}
