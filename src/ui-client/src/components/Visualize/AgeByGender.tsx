/* Copyright (c) 2022, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */ 

import React from 'react';
import { Bar, BarChart, LabelList, Rectangle, ResponsiveContainer, XAxis, YAxis } from 'recharts';
import { visualizationConfig } from '../../config/visualization';
import { AgeByGenderData } from '../../models/cohort/DemographicDTO';

interface Props {
    data: AgeByGenderData;
    delay: number;
    height: number;
    width: number;
}

export class AgeByGender extends React.PureComponent<Props> {
    private className = 'visualization-agebygender';
    private maxWidth = 500;
    
    public render() {
        const config = visualizationConfig.demographics.ageByGender;
        const { height, width } = this.props;
        const c = this.className;
        const w = width > this.maxWidth ? this.maxWidth : width;
        const stackHeight = height / 2;
        let max = 0;
        const data: any[] = Object.keys(this.props.data.buckets)
            .map((d) => {
                const bucket = this.props.data.buckets[d];
                if (bucket.females > max) { max = bucket.females; }
                if (bucket.males > max) { max = bucket.males; }
                return {
                    ...bucket,
                    label: d,
                    sum: bucket.females + bucket.males + bucket.others
                }
            });
        
        /*
         * recharts 3 drops zero-size bars, and their labels, unless the bar has a custom shape.
         * Rectangle is the default bar shape, so passing it keeps zero values labeled.
         * accessibilityLayer is off as in recharts 2, where charts weren't keyboard focusable.
         */
        return (
            <div className={`${c}-column`} style={{ height, width: w }}>
                <div style={{ height: stackHeight }}>
                    <ResponsiveContainer >
                        <BarChart data={data} barSize={config.barSize} barCategoryGap={config.barCategoryGap} className={`${c}-female`} accessibilityLayer={false}
                                margin={{top: 20, right: 0, left: 0, bottom: 10}}>
                            <XAxis dataKey="label" type="category" interval={0} axisLine={false} />
                            <YAxis label={{ value: "Females", dx: -5 }} width={75} domain={[0, max]} axisLine={false} />
                            <Bar dataKey="females" fill={config.colorFemale} shape={<Rectangle />}>
                                <LabelList dataKey="females" position="top" formatter={this.formatNumber} />
                            </Bar>
                        </BarChart>
                    </ResponsiveContainer>
                </div>
                <div style={{ height: stackHeight }}>
                    <ResponsiveContainer >
                        <BarChart data={data} barSize={config.barSize} barCategoryGap={config.barCategoryGap} className={`${c}-male`} accessibilityLayer={false}
                                margin={{top: 20, right: 0, left: 0, bottom: 10}} >
                            <XAxis dataKey="label" type="category" interval={0} axisLine={false} />
                            <YAxis label={{ value: "Males", dx: -5 }} width={75} domain={[0, max]} axisLine={false}/>
                            <Bar dataKey="males" fill={config.colorMale} shape={<Rectangle />}>
                                <LabelList dataKey="males" position="top" formatter={this.formatNumber} />
                            </Bar>
                        </BarChart>
                    </ResponsiveContainer>
                </div>
            </div>
        );
    }

    private formatNumber = (val: any) => val.toLocaleString();
}