/* Copyright (c) 2026, UW Medicine Research IT, University of Washington
 * Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
 * This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 */

import React, { useRef } from 'react';
import {
    ConnectDragPreview, ConnectDragSource, ConnectDropTarget,
    DragSourceMonitor, DropTargetMonitor, useDrag, useDrop
} from 'react-dnd';

/*
 * react-dnd 14 removed the DragSource and DropTarget wrappers that Leaf's class
 * components use. These rebuild them on the useDrag and useDrop hooks, so the
 * wrapped component gets the same props as before: the connector functions plus
 * whatever `collect` returns. Spec functions are called with the component's
 * latest props. Like the old wrappers, these re-render only when their props
 * change (shallow compare) or the collected values change.
 */

export interface DragSourceSpec<Props> {
    beginDrag: (props: Props, monitor: DragSourceMonitor<any, any>) => any;
    canDrag?: (props: Props, monitor: DragSourceMonitor<any, any>) => boolean;
    endDrag?: (props: Props, monitor: DragSourceMonitor<any, any>) => void;
}

export interface DropTargetSpec<Props> {
    canDrop?: (props: Props, monitor: DropTargetMonitor<any, any>) => boolean;
    drop?: (props: Props, monitor: DropTargetMonitor<any, any>) => any;
}

export interface DragSourceProps {
    connectDragPreview?: ConnectDragPreview;
    connectDragSource?: ConnectDragSource;
}

export interface DropTargetProps {
    connectDropTarget?: ConnectDropTarget;
}

const nameOf = (component: React.ComponentType<any>) => component.displayName || component.name || 'Component';

export const DragSource = <Props, >(
    type: string,
    spec: DragSourceSpec<Props>,
    collect: (monitor: DragSourceMonitor<any, any>) => object
) => (Component: React.ComponentType<Props>) => {
    const Wrapped = Component as React.ComponentType<any>;
    const Source = (props: Props) => {
        const propsRef = useRef(props);
        propsRef.current = props;

        const [ collected, connectDragSource, connectDragPreview ] = useDrag(() => ({
            type,
            item: (monitor: DragSourceMonitor) => spec.beginDrag(propsRef.current, monitor),
            canDrag: spec.canDrag && ((monitor: DragSourceMonitor) => spec.canDrag!(propsRef.current, monitor)),
            end: spec.endDrag && ((item: any, monitor: DragSourceMonitor) => spec.endDrag!(propsRef.current, monitor)),
            collect
        }), []);

        return <Wrapped {...props} {...collected} connectDragSource={connectDragSource} connectDragPreview={connectDragPreview} />;
    };
    Source.displayName = `DragSource(${nameOf(Component)})`;
    return React.memo(Source);
};

export const DropTarget = <Props, >(
    type: string,
    spec: DropTargetSpec<Props>,
    collect: (monitor: DropTargetMonitor<any, any>) => object
) => (Component: React.ComponentType<Props>) => {
    const Wrapped = Component as React.ComponentType<any>;
    const Target = (props: Props) => {
        const propsRef = useRef(props);
        propsRef.current = props;

        const [ collected, connectDropTarget ] = useDrop(() => ({
            accept: type,
            canDrop: spec.canDrop && ((item: any, monitor: DropTargetMonitor) => spec.canDrop!(propsRef.current, monitor)),
            drop: spec.drop && ((item: any, monitor: DropTargetMonitor) => spec.drop!(propsRef.current, monitor)),
            collect
        }), []);

        return <Wrapped {...props} {...collected} connectDropTarget={connectDropTarget} />;
    };
    Target.displayName = `DropTarget(${nameOf(Component)})`;
    return React.memo(Target);
};
