/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import React from 'react';
import { DotItemDotProps, Line, LineChart } from 'recharts';
import { XY, PatientListColumnType, PatientListColumn } from '../../models/patientList/Column';

interface Props {
    className?: string;
    column: PatientListColumn;
    index: number;
    value: any;
}

export default class Tuple extends React.PureComponent<Props> {
    private lastSparklineValIndex: number = 0;
    
    public render() {
        const { className, column } = this.props;
        const c = className ? className : 'patientlist';
        const val = this.getValueDisplay();

        return (
            <td className={`${c}-tuple ${PatientListColumnType[column.type]}`}>
                {val}
            </td>
        )
    }

    private createSparkline = (vals: XY[]) => {
        if (!vals || !vals.length) { return null; }
        this.lastSparklineValIndex = vals.length - 1;
        // accessibilityLayer is off as in recharts 2: otherwise each sparkline is a tab stop.
        return (
            <LineChart width={200} height={40} data={vals} margin={{ top: 8, bottom: 8, left: 5, right: 40 }} accessibilityLayer={false}>
                <Line 
                    dataKey="y" 
                    dot={this.createSparklineDotAndLabel} 
                    animationBegin={this.props.index * 100} 
                    isAnimationActive={false} 
                    type="linear" 
                    key="0"
                />
            </LineChart> 
        );
    }

    private createSparklineDotAndLabel = (props: DotItemDotProps) => {
        if (props.index === this.lastSparklineValIndex) {
            return (
                <g key="0">
                    <circle cx={props.cx} cy={props.cy} r={2.5} stroke="transparent" strokeWidth={1} fill="#F44336" />
                    <text x={props.cx + 5} y={props.cy} dy={4} key={'0'} textAnchor="start">
                        {props.value}
                    </text>
                </g>
            )
        }
        return null;
    }

    private getValueDisplay = () => {
        const { column, value } = this.props;
        return (
              column.type === PatientListColumnType.Sparkline ? this.createSparkline(value) 
            : column.type === PatientListColumnType.DateTime && !!value ? new Date(value).toLocaleString() 
            : column.id === 'age' && value === -1 ? '>89'
            : value
        );
    }
}