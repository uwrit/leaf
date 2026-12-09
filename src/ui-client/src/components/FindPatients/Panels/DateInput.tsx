/* Copyright (c) 2026, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */

import React from 'react';
import { DayPicker } from 'react-day-picker';
import 'react-day-picker/style.css';

/*
 * A text input with a calendar that opens below it, for typing or picking a date.
 * It behaves like the DayPickerInput component of react-day-picker 7, which later
 * versions removed.
 */
interface Props {
    className: string;
    formatDate: (date: Date) => string;
    onDayChange: (day: Date | undefined, input: string) => any;
    onPickerHide: () => any;
    placeholder: string;
    selected?: Date;
    value: string;
}

interface State {
    month: Date;
    showOverlay: boolean;
}

/*
 * Same delay as DayPickerInput before closing the calendar after a day is clicked.
 */
const HIDE_AFTER_DAY_CLICK_MS = 100;

/*
 * Parses 'YYYY-M-D' text the way DayPickerInput did. Dates are set
 * to noon to avoid time zone issues. Returns undefined for anything else.
 */
export const parseDate = (input: string): Date | undefined => {
    const split = input.split('-');
    if (split.length !== 3) { return undefined; }

    const year = parseInt(split[0], 10);
    const month = parseInt(split[1], 10) - 1;
    const day = parseInt(split[2], 10);
    if (isNaN(year) || String(year).length > 4 || isNaN(month) || isNaN(day) || day <= 0 || day > 31 || month < 0 || month >= 12) {
        return undefined;
    }
    return new Date(year, month, day, 12, 0, 0, 0);
};

/*
 * Returns the date if it is a valid Date object (dates of saved queries can be strings).
 */
const validDate = (date?: Date): Date | undefined => {
    return date instanceof Date && !isNaN(date.getTime()) ? date : undefined;
};

export default class DateInput extends React.PureComponent<Props, State> {
    private input: HTMLInputElement | null = null;
    private overlayHasFocus = false;
    private hideTimeout: any;
    private inputBlurTimeout: any;
    private inputFocusTimeout: any;
    private overlayBlurTimeout: any;

    constructor(props: Props) {
        super(props);
        this.state = {
            month: parseDate(props.value) || new Date(),
            showOverlay: false
        };
    }

    public componentWillUnmount() {
        clearTimeout(this.hideTimeout);
        clearTimeout(this.inputBlurTimeout);
        clearTimeout(this.inputFocusTimeout);
        clearTimeout(this.overlayBlurTimeout);
    }

    public render() {
        const { className, placeholder, selected, value } = this.props;
        const { month, showOverlay } = this.state;
        const c = className;
        const selectedDay = validDate(selected) || parseDate(value);

        return (
            <div className={`${c}-date-input`}>
                <input
                    ref={this.setInput}
                    onBlur={this.handleInputBlur}
                    onChange={this.handleInputChange}
                    onClick={this.showDayPicker}
                    onFocus={this.handleInputFocus}
                    onKeyDown={this.handleInputKeyDown}
                    onKeyUp={this.handleInputKeyUp}
                    placeholder={placeholder}
                    value={value}
                />
                {showOverlay &&
                <div className={`${c}-overlay-wrapper`}>
                    <div
                        className={`${c}-overlay`}
                        onBlur={this.handleOverlayBlur}
                        onFocus={this.handleOverlayFocus}
                        onMouseDown={this.preventFocusChange}>
                        <DayPicker
                            mode="single"
                            required={true}
                            month={month}
                            onMonthChange={this.handleMonthChange}
                            onSelect={this.handleDaySelect}
                            selected={selectedDay}
                        />
                    </div>
                </div>
                }
            </div>
        );
    }

    private setInput = (el: HTMLInputElement | null) => this.input = el;

    /*
     * Focus stays in the input while the calendar is used, as with DayPickerInput:
     * clicks in the calendar don't take focus, and if the calendar takes it anyway
     * (it focuses the day clicked), it is given back to the input. The calendar only
     * closes on blur if focus has left both.
     */
    private preventFocusChange = (e: React.MouseEvent) => e.preventDefault();

    private handleInputFocus = () => {
        this.showDayPicker();
        clearTimeout(this.inputFocusTimeout);
        this.inputFocusTimeout = setTimeout(() => { this.overlayHasFocus = false; }, 2);
    }

    private handleInputBlur = () => {
        clearTimeout(this.inputBlurTimeout);
        this.inputBlurTimeout = setTimeout(() => {
            if (!this.overlayHasFocus) { this.hideDayPicker(); }
        }, 1);
    }

    private handleOverlayFocus = () => {
        this.overlayHasFocus = true;
        if (this.input) { this.input.focus(); }
    }

    private handleOverlayBlur = () => {
        clearTimeout(this.overlayBlurTimeout);
        this.overlayBlurTimeout = setTimeout(() => { this.overlayHasFocus = false; }, 3);
    }

    /*
     * Opens the calendar on the month of the date typed, if any.
     */
    private showDayPicker = () => {
        const { value } = this.props;
        if (this.state.showOverlay) { return; }

        const month = value ? parseDate(value) : new Date();
        this.setState(state => ({ showOverlay: true, month: month || state.month }));
    }

    private hideDayPicker = () => {
        if (!this.state.showOverlay) { return; }
        this.setState({ showOverlay: false }, this.props.onPickerHide);
    }

    private handleMonthChange = (month: Date) => this.setState({ month });

    /*
     * Fills the input with the day clicked and closes the calendar shortly after.
     */
    private handleDaySelect = (date: Date) => {
        const { formatDate, onDayChange } = this.props;
        const day = new Date(date.getFullYear(), date.getMonth(), date.getDate(), 12, 0, 0, 0);
        this.setState({ month: day });
        onDayChange(day, formatDate(day));
        clearTimeout(this.hideTimeout);
        this.hideTimeout = setTimeout(this.hideDayPicker, HIDE_AFTER_DAY_CLICK_MS);
    }

    /*
     * Passes the typed text along with the date it parses to, if any,
     * and shows that date's month in the calendar.
     */
    private handleInputChange = (e: React.ChangeEvent<HTMLInputElement>) => {
        const { onDayChange } = this.props;
        const input = e.currentTarget.value;
        const day = input.trim() === '' ? undefined : parseDate(input);

        if (day) { this.setState({ month: day }); }
        onDayChange(day, input);
    }

    private handleInputKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
        if (e.key === 'Tab') { this.hideDayPicker(); }
        else                 { this.showDayPicker(); }
    }

    private handleInputKeyUp = (e: React.KeyboardEvent<HTMLInputElement>) => {
        if (e.key === 'Escape') { this.hideDayPicker(); }
        else                    { this.showDayPicker(); }
    }
}
