/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

import { useLayoutEffect, useRef, useState } from 'react';

/**
 * The height from the top of an element to the bottom of the window, less `bottomSpace`. The element
 * takes it as its own height, so a dashboard fills the window and the page does not scroll.
 */
export const useFillWindow = (bottomSpace: number) => {
    const ref = useRef<HTMLDivElement>(null);
    const [height, setHeight] = useState<number>();

    useLayoutEffect(() => {
        const measure = () => {
            if (ref.current) {
                setHeight(Math.max(0, Math.floor(window.innerHeight - ref.current.getBoundingClientRect().top - bottomSpace)));
            }
        };

        measure();
        window.addEventListener('resize', measure);

        return () => window.removeEventListener('resize', measure);
    }, [bottomSpace]);

    return [ref, height] as const;
};
