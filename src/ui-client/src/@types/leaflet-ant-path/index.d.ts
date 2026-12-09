/* Copyright (c) 2026, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

declare module "leaflet-ant-path" {

    import { FeatureGroup, LatLngExpression, PathOptions } from "leaflet";

    export interface AntPathOptions extends PathOptions {
        delay?: number;
        dashArray?: number[] | string;
        hardwareAcceleration?: boolean;
        paused?: boolean;
        pulseColor?: string;
        reverse?: boolean;
    }

    export class AntPath extends FeatureGroup {
        setLatLngs(latlngs: LatLngExpression[]): this;
        setStyle(style: AntPathOptions): this;
    }

    export function antPath(path: LatLngExpression[], options?: AntPathOptions): AntPath;
}
