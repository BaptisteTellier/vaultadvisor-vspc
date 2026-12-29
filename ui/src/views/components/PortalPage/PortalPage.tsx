import React, { useEffect } from 'react';
import { AppLayoutBody, PageTitle } from '@veeam/components';
import { useTranslation } from 'react-i18next';
import styled from 'styled-components';

import { usePluginApi } from '#/core/api';
import { publishPortalMenu } from '#/core/helpers';

// The portal shows the page in a frame, and the body of the document does not scroll (index.html).
const Frame = styled.div`
    height: 100%;
    overflow-y: auto;
`;

export interface PortalPageProps {
    /** The key of the title. It is also the title of the layout file that puts the page into the menu of the portal. */
    titleKey: 'DASHBOARD' | 'OPPORTUNITIES' | 'VAULTS' | 'SIMULATOR' | 'SETTINGS';
    children: React.ReactNode;
}

/** A page in a frame of the portal. The portal draws its header and its menu, so the page brings only its title. */
export const PortalPage: React.FC<PortalPageProps> = ({ titleKey, children }) => {
    const { t } = useTranslation();
    const api = usePluginApi();

    // The script in the portal's page follows this copy of the choice (ui-script/portal-menu.js).
    useEffect(() => {
        api.getPortalMenu()
            .then(publishPortalMenu)
            .catch(() => undefined);
    }, [api]);

    return (
        <Frame>
            <AppLayoutBody pageTitle={<PageTitle title={t($ => $[titleKey])} />}>{children}</AppLayoutBody>
        </Frame>
    );
};
