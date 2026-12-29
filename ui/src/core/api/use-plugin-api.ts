/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

import { useMemo } from 'react';
import { useGlobalServices } from '@veeam-vspc/shared/components';

import { PluginApi } from './plugin-api';

/**
 * The plugin's API bound to the portal's transport, memoised so that it keeps its identity between
 * renders: an effect, or a `usePolledResource` load built with `useCallback`, that depends on it would
 * otherwise run again after every render. (A grid does not refetch when its `data` callback changes:
 * it uses the new one from its next fetch on.)
 */
export const usePluginApi = (): PluginApi => {
    const { transportService } = useGlobalServices();

    return useMemo(() => new PluginApi(transportService), [transportService]);
};
