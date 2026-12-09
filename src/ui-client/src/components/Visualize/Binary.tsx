/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import React from 'react';
import { Row } from 'reactstrap';
import { Bar, BarChart, Cell, LabelList, Rectangle, ResponsiveContainer, XAxis, YAxis } from 'recharts';
import { visualizationConfig } from '../../config/visualization';
import { BinarySplit, BinarySplitPair} from '../../models/cohort/DemographicDTO';

interface Props {
    data: BinarySplitPair[];
    delay: number;
    height: number;
    width: number;
}

export class Binary extends React.PureComponent<Props> {
    private maxColWidth = 260;

    public render() {
        const config = visualizationConfig.demographics.binary;
        const { height, width, delay } = this.props;
        const colWidth = (width / 2) > this.maxColWidth ? this.maxColWidth : (width / 2);
        const leftBars = this.props.data
            .map((d: BinarySplitPair) => {
                const val = d.left;
                return {
                    ...val,
                    // @ts-ignore
                    color: config.colors[d.category].left, 
                    dummyValue: 0,
                    value: -val.value
                };
            });
        const rightBars = this.props.data
            .map((d: BinarySplitPair) => {
                const val = d.right;
                return {
                    ...val,
                    // @ts-ignore
                    color: config.colors[d.category].right,
                    dummyValue: 0
                };
            });

        if (!leftBars.length && !rightBars.length) { return null; }

        /*
         * Each row is a category on a hidden YAxis: without one, recharts 3 assumes a numeric axis.
         * The point scale spaces the rows as recharts 2 did, first and last on the plot's edges.
         * The 0-width "dummyValue" bars carry the category labels. recharts 3 drops zero-size bars,
         * and their labels, unless the bar has a custom shape. Rectangle is the default bar shape,
         * so passing it keeps zero values labeled.
         * accessibilityLayer is off as in recharts 2, where charts weren't keyboard focusable.
         */
        return (
            <Row >
                <div className="visualization-ataglance-column visualization-ataglance-left" style={{ height, width: colWidth }}>
                    <ResponsiveContainer>
                        <BarChart data={leftBars} barCategoryGap={1} layout={'vertical'} accessibilityLayer={false} margin={{top: 50, right: 0, left: 50, bottom: 50}}>
                            <XAxis type="number" hide={true} axisLine={false} />
                            <YAxis type="category" scale="point" hide={true} />
                            <Bar barSize={1} dataKey="dummyValue" isAnimationActive={false} shape={<Rectangle />}>
                                <LabelList dataKey="label" position="insideBottomRight" />
                            </Bar>
                            <Bar animationBegin={delay} barSize={config.barSize} dataKey="value" isAnimationActive={true} shape={<Rectangle />}>
                                {leftBars.map((d: BinarySplit) => <Cell key={d.label} className={d.label} fill={d.color} />)}
                                <LabelList dataKey="value" formatter={this.formatNegativeNumber} position="insideRight" offset={-38} />
                            </Bar>
                        </BarChart>
                    </ResponsiveContainer>
                </div>
                <div className="visualization-ataglance-column visualization-ataglance-right" style={{ height, width: colWidth }}>
                    <ResponsiveContainer>
                        <BarChart data={rightBars} barCategoryGap={2} layout={'vertical'} accessibilityLayer={false} margin={{top: 50, right: 50, left: 0, bottom: 50}}>
                            <XAxis type="number" hide={true} axisLine={false} />
                            <YAxis type="category" scale="point" hide={true} />
                            <Bar barSize={1} dataKey="dummyValue" isAnimationActive={false} shape={<Rectangle />}>
                                <LabelList dataKey="label" position="insideBottomLeft" />
                            </Bar>
                            <Bar animationBegin={delay} barSize={config.barSize} dataKey="value" isAnimationActive={true} shape={<Rectangle />}>
                                {rightBars.map((d: BinarySplit) => <Cell key={d.label} className={d.label} fill={d.color} />)}
                                <LabelList dataKey="value" position="right" formatter={this.formatNumber} />
                            </Bar>
                        </BarChart>
                    </ResponsiveContainer>
                </div>
            </Row>);
    }

    private formatNegativeNumber = (d: any) => Math.abs(+d).toLocaleString(); 

    private formatNumber = (val: any) => val.toLocaleString();
}

