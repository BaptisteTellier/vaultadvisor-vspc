/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

import { useEffect, useState } from 'react';
import { useGlobalContext } from '@veeam-vspc/shared/components';
import { canCancelInterval } from '@veeam-vspc/shared/vspc/helpers';

export interface PolledResource<T> {
    /** The last answer. It stays when a later load fails, so a dashboard does not blank on one lost request. */
    data?: T;
    loading: boolean;
    failed: boolean;
}

/**
 * Loads a resource now and again every `intervalMs`, until the session ends or the component unmounts.
 * `load` has to keep its identity between renders (wrap it in `useCallback`), or the timer restarts on each one.
 */
export const usePolledResource = <T,>(load: () => Promise<T>, intervalMs: number): PolledResource<T> => {
    const { appState } = useGlobalContext();
    const [resource, setResource] = useState<PolledResource<T>>({ loading: true, failed: false });

    useEffect(() => {
        // An answer that arrives after the page is gone must not set state on it.
        let active = true;

        const run = () =>
            load().then(
                data => active && setResource({ data, loading: false, failed: false }),
                () => active && setResource(previous => ({ data: previous.data, loading: false, failed: true })),
            );

        void run();

        const timer = setInterval(() => {
            // The portal parks its own background traffic when the session ends. A timer of the plugin has to follow.
            if (canCancelInterval(appState)) {
                clearInterval(timer);
                return;
            }

            void run();
        }, intervalMs);

        return () => {
            active = false;
            clearInterval(timer);
        };
    }, [load, appState, intervalMs]);

    return resource;
};
