/**
 * Copyright © Veeam Software Group GmbH.
 */

import React from 'react';
import { Outlet } from 'react-router-dom';
import { GoBackButton } from '@veeam/components';
import { PortalBodyLayout, useGlobalAppData, useGlobalContext } from '@veeam-vspc/shared/components';
import { useTranslation } from 'react-i18next';
import { observer } from 'mobx-react-lite';

import type { VspcAppRouteItem } from '@veeam-vspc/shared/components';
import { NavigationMenuState } from '@veeam-vspc/shared/vspc/enums';

export interface AppPortalBodyLayoutProps {
    currentPath?: string;
    items: VspcAppRouteItem[];
}

export const AppPortalBodyLayout: React.FC<AppPortalBodyLayoutProps> = observer(({ currentPath = '', items }) => {
    const { t } = useTranslation();
    const globalAppData = useGlobalAppData();
    const { getLoginPath } = useGlobalContext();

    return (
        <PortalBodyLayout
            currentPath={currentPath}
            items={items}
            portalSideMenuProps={{
                renderHeader: () => (
                    <GoBackButton
                        text={t($ => $.GO_BACK)}
                        compact={globalAppData.navigationMenuState === NavigationMenuState.Collapsed}
                        onClick={event => {
                            event.preventDefault();
                            window.location.assign(getLoginPath());
                        }}
                    />
                ),
            }}
        >
            <Outlet key={currentPath} />
        </PortalBodyLayout>
    );
});
