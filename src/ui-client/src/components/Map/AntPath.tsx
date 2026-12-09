/* Copyright (c) 2026, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import { createElementObject, createPathComponent, PathProps } from '@react-leaflet/core';
import { LatLngExpression } from 'leaflet';
import { AntPath as LeafletAntPath, antPath, AntPathOptions } from 'leaflet-ant-path';

interface Props extends PathProps {
    options?: AntPathOptions;
    positions: LatLngExpression[];
}

/*
 * Animated line between sites, from the leaflet-ant-path plugin. Replaces react-leaflet-ant-path,
 * which only supports react-leaflet 1. Updates the same way: new positions are applied, and the
 * new options are merged over the previous ones.
 */
const AntPath = createPathComponent<LeafletAntPath, Props>(
    ({ options, positions }, context) => createElementObject(antPath(positions, options), context),
    (layer, props, prevProps) => {
        if (props.positions !== prevProps.positions) {
            layer.setLatLngs(props.positions);
        }
        layer.setStyle({ ...prevProps.options, ...props.options });
    }
);

export default AntPath;
