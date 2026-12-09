/* Copyright (c) 2026, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import { LatLngBounds } from 'leaflet';
import { useEffect, useRef } from 'react';
import { useMap } from 'react-leaflet';

interface Props {
    bounds: LatLngBounds;
}

/*
 * react-leaflet 4 only reads a map's bounds when the map is created. Placed inside a map, this
 * fits the map to new bounds whenever they change, as react-leaflet 1 did.
 */
const FitBounds = ({ bounds }: Props): null => {
    const map = useMap();
    const prevBounds = useRef(bounds);

    useEffect(() => {
        if (!bounds.equals(prevBounds.current)) {
            map.fitBounds(bounds);
        }
        prevBounds.current = bounds;
    }, [ map, bounds ]);

    return null;
};

export default FitBounds;
