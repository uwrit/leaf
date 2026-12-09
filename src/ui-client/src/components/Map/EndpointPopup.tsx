/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import { LatLngTuple } from 'leaflet';
import React from 'react'
import CountUp from 'react-countup';
import { Popup } from 'react-leaflet'
import { NetworkIdentity } from '../../models/NetworkResponder';
import { PatientCountState } from '../../models/state/CohortState';
import './EndpointPopup.css'

interface Props {
    id: NetworkIdentity;
    count: PatientCountState;
}

export default class EndpointPopup extends React.PureComponent<Props> {
    private position?: LatLngTuple;

    public render() {
        const { id, count } = this.props;
        const countDisplay = 
            <CountUp className="cohort-summary-count-number" 
                start={0} 
                end={count.value} 
                duration={1.0} 
                decimals={0} 
                formattingFn={this.formatNumber} 
            />;
        if (!id.latitude || !id.longitude) { return null; }
        

        return (
            <Popup position={this.getPosition(+id.latitude, +id.longitude)} 
                   closeOnClick={false} 
                   autoClose={false} 
                   closeButton={false} 
                   closeOnEscapeKey={false}>
                <div className="endpoint-popup-wrapper">
                    <div className="endpoint-popup-body">
                        <span className="endpoint-popup-patients">
                            {countDisplay}
                            {this.getTrailingText(count.plusMinus, count.withinLowCellThreshold)}
                        </span>
                    </div>
                    <div className="endpoint-popup-header">
                        <div className="endpoint-popup-header-name" style={{ color: id.primaryColor }}>{id.name}</div>
                    </div>
                </div>
            </Popup>
        );
    }

    /*
     * react-leaflet 4 reopens a popup whenever its position changes, which also restarts the count
     * animation. Keep the same position array until the coordinates change.
     */
    private getPosition = (lat: number, lng: number): LatLngTuple => {
        if (!this.position || this.position[0] !== lat || this.position[1] !== lng) {
            this.position = [ lat, lng ];
        }
        return this.position;
    }

    private getTrailingText = (plusMinus: number, withinLowCellThreshold: boolean) => {
        let text = '';
        if (withinLowCellThreshold) { text = ' or less'; }
        else if (plusMinus > 0)     { text = ` +/- ${plusMinus}`; }

        return <span className="endpoint-popup-patients-plusminus">{text}</span>
    }

    private formatNumber = (value: number) => value.toLocaleString();
}
