/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import { LatLng, Map as LeafletMap } from 'leaflet';
import React from 'react';
import { MapContainer, TileLayer } from 'react-leaflet';
import { Dispatch } from 'redux';
import { connect } from 'react-redux'
import { setViewport } from '../../actions/map';
import AntPath from '../../components/Map/AntPath';
import { antPathOptionTypes } from '../../components/Map/AntPathTypes';
import EndpointMarker from '../../components/Map/EndpointMarker';
import EndpointPopup from '../../components/Map/EndpointPopup';
import { AppState, MapState } from '../../models/state/AppState';
import { CohortStateType } from '../../models/state/CohortState';
import { CohortState } from '../../models/state/CohortState';
import { Viewport} from '../../models/state/Map';
import { NetworkIdentity } from '../../models/NetworkResponder';
import { CalculateGeodesicLine } from '../../utils/calculateGeodesicLine';
import computeDimensions from '../../utils/computeDimensions';
import 'leaflet/dist/leaflet.css';
import './LeafMap.css'

interface OwnProps {
    tileUrl: string;
}

interface StateProps {
    cohort: CohortState;
    networkResponders: Map<number,NetworkIdentity>;
    map: MapState;
}

interface DispatchProps {
    setViewport: (v: Viewport) => void;
}

type Props = StateProps & OwnProps & DispatchProps;

interface State {
    height: number;
    width: number;
}

export class LeafMap extends React.Component<Props, State> {
    private map: LeafletMap | null = null;

    constructor(props: Props) {
        super(props);
        this.state = {
            height: 0,
            width: 0
        };
    }

    public updateDimensions = () => {
        const dimensions = computeDimensions();
        this.setState({ height: dimensions.height, width: dimensions.contentWidth });
    }

    public componentWillMount() {
        this.updateDimensions();
    }

    public componentDidMount() {
        window.addEventListener('resize', this.updateDimensions);
    }

    public componentDidUpdate(prevProps: Props, prevState: State) {
        /*
         * react-leaflet 4 applies the map's style only when the map is created, so resize the
         * map's container here and let Leaflet recompute its size.
         */
        const { height, width } = this.state;
        if (this.map && (height !== prevState.height || width !== prevState.width)) {
            const container = this.map.getContainer();
            container.style.height = `${height}px`;
            container.style.width = `${width}px`;
            this.map.invalidateSize();
        }
    }

    public componentWillUnmount() {
        window.removeEventListener('resize', this.updateDimensions);
    }

    public render() {
        const { networkResponders, cohort, tileUrl, map } = this.props;
        const { width, height } = this.state;
        const markers: any[] = [];
        const popups: any[] = [];
        const paths: any[] = [];
        const home = networkResponders.get(0)!;
        const responders: NetworkIdentity[] = networkResponders.size > 0 && cohort.networkCohorts.size > 0
            ? [ ...networkResponders.values() ].filter((n: NetworkIdentity) => n.enabled && !n.isGateway && n.latitude && n.longitude)
            : [];

        for (const nr of responders) {
            const netCohort = cohort.networkCohorts.get(nr.id);
            markers.push(<EndpointMarker key={nr.id} position={new LatLng(nr.latitude!, nr.longitude!)} queryState={netCohort!.count.state} />);
            popups.push(<EndpointPopup key={nr.id} id={nr} count={netCohort!.count}  />)

            if (home && !home.isGateway && nr.id > 0) {
                const opts = cohort!.count.state === CohortStateType.LOADED ? antPathOptionTypes.RESULT_RECEIVED : antPathOptionTypes.SENDING_QUERY;
                const line = CalculateGeodesicLine([ home.latitude, home.longitude ], [ nr.latitude, nr.longitude ]);
                if (home.enabled) {
                    paths.push(<AntPath key={nr.id} options={opts} positions={line}/>);
                }
            }
        }
    
        return (
            <MapContainer 
                ref={this.setMap}
                minZoom={4} 
                maxZoom={10}
                style={{ height, width }}
                bounds={map.viewport.bounds}
                zoom={map.viewport.zoom}>
                <TileLayer
                    attribution='&copy; <a href="http={true}://osm.org/copyright">OpenStreetMap</a> contributors'
                    url={tileUrl}
                />
                {popups}
                {markers}
                {paths}
            </MapContainer>
        );
    }

    private setMap = (map: LeafletMap | null) => {
        this.map = map;
    }
}

const mapStateToProps = (state: AppState, ownProps: OwnProps): StateProps => {
    return { 
        cohort: state.cohort,
        map: state.map,
        networkResponders: state.responders
    };
}

const mapDispatchToProps = (dispatch: Dispatch<any>, ownProps: OwnProps) : DispatchProps => {
    return { 
        setViewport: (viewport: Viewport) => {
            dispatch(setViewport(viewport))
        }
    };
}

export default connect<StateProps, DispatchProps, OwnProps, AppState>
    (mapStateToProps, mapDispatchToProps)(LeafMap)