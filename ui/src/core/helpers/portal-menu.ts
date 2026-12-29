import type { PortalMenu } from '#/core/api';

/** Read by ui-script/portal-menu.js in the page of the portal. The two share this key and this shape. */
const StorageKey = 'vaultadvisor.portal-menu';

export const publishPortalMenu = (menu: PortalMenu): void => {
    try {
        localStorage.setItem(StorageKey, JSON.stringify({ ...menu, at: Date.now() }));
    } catch {
        // Without the storage the portal shows every entry.
    }
};
