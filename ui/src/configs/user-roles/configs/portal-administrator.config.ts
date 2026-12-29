import { UserRole } from '@veeam-vspc/shared/vspc/models/web-ui';

import type { UserConfigData } from '@veeam-vspc/shared/vspc/core';

import { AppPortalLayout } from '#/views/components';

import { pluginRoutes, portalRoutes } from '../routes';

/**
 * The only role that opens the plugin. It agrees with the roles in the layout files (layout-config) and with the policy of
 * the service, which refuses every other role.
 */
export const portalAdministratorConfig: UserConfigData<typeof UserRole.PortalAdministrator, any> = {
    role: UserRole.PortalAdministrator,
    routes: [
        {
            path: '',
            index: true,
            component: AppPortalLayout,
            items: pluginRoutes,
        },
        ...portalRoutes,
    ],
    sections: [],
};
