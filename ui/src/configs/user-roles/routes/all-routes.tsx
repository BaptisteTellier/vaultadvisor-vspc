import {
    Calculator,
    CalculatorFilled,
    CloudDatabase,
    CloudDatabaseFilled,
    FlagCheckered,
    FlagCheckeredFilled,
    Home,
    HomeFilled,
    Settings,
    SettingsFilled,
    TargetArrow,
    TargetArrowFilled,
} from '@veeam/icons';
import { RouteLevels } from '@veeam-vspc/shared/vspc/stores';

import type { VspcAppRouteItem } from '@veeam-vspc/shared/components';

import type { PluginLang } from '#/configs/languages';

import { PortalPaths, RouteIds, RoutePaths } from '#/configs/enums';
import { PortalPage } from '#/views/components';
import { DashboardPage } from '#/views/pages/DashboardPage';
import { GettingStartedPage } from '#/views/pages/GettingStartedPage';
import { OpportunitiesPage } from '#/views/pages/OpportunitiesPage';
import { SettingsPage } from '#/views/pages/SettingsPage';
import { SimulatorPage } from '#/views/pages/SimulatorPage';
import { VaultsPage } from '#/views/pages/VaultsPage';

export const allRoutes: Record<RouteIds, VspcAppRouteItem> = {
    [RouteIds.GettingStarted]: {
        path: RoutePaths.GettingStarted,
        exact: true,
        index: true,
        component: GettingStartedPage,
        navIcon: ({ active }) => (active ? <FlagCheckeredFilled /> : <FlagCheckered />),
        level: RouteLevels.NavMenuItem,
        navNameKey: 'GETTING_STARTED' as PluginLang['GETTING_STARTED'],
    },
    [RouteIds.Dashboard]: {
        path: RoutePaths.Dashboard,
        exact: true,
        component: DashboardPage,
        navIcon: ({ active }) => (active ? <HomeFilled /> : <Home />),
        level: RouteLevels.NavMenuItem,
        navNameKey: 'DASHBOARD' as PluginLang['DASHBOARD'],
    },
    [RouteIds.Opportunities]: {
        path: RoutePaths.Opportunities,
        exact: true,
        component: OpportunitiesPage,
        navIcon: ({ active }) => (active ? <TargetArrowFilled /> : <TargetArrow />),
        level: RouteLevels.NavMenuItem,
        navNameKey: 'OPPORTUNITIES' as PluginLang['OPPORTUNITIES'],
    },
    [RouteIds.Vaults]: {
        path: RoutePaths.Vaults,
        exact: true,
        component: VaultsPage,
        navIcon: ({ active }) => (active ? <CloudDatabaseFilled /> : <CloudDatabase />),
        level: RouteLevels.NavMenuItem,
        navNameKey: 'VAULTS' as PluginLang['VAULTS'],
    },
    [RouteIds.Simulator]: {
        path: RoutePaths.Simulator,
        exact: true,
        component: SimulatorPage,
        navIcon: ({ active }) => (active ? <CalculatorFilled /> : <Calculator />),
        level: RouteLevels.NavMenuItem,
        navNameKey: 'SIMULATOR' as PluginLang['SIMULATOR'],
    },
    [RouteIds.Settings]: {
        path: RoutePaths.Settings,
        exact: true,
        component: SettingsPage,
        navIcon: ({ active }) => (active ? <SettingsFilled /> : <Settings />),
        level: RouteLevels.NavMenuItem,
        navNameKey: 'SETTINGS' as PluginLang['SETTINGS'],
    },
};

/** The pages in the window of the plugin, in the order of its menu. */
export const pluginRoutes: VspcAppRouteItem[] = [
    allRoutes[RouteIds.GettingStarted],
    allRoutes[RouteIds.Dashboard],
    allRoutes[RouteIds.Opportunities],
    allRoutes[RouteIds.Vaults],
    allRoutes[RouteIds.Simulator],
    allRoutes[RouteIds.Settings],
];

const DashboardPortalPage = () => (
    <PortalPage titleKey='DASHBOARD'>
        <DashboardPage />
    </PortalPage>
);

const OpportunitiesPortalPage = () => (
    <PortalPage titleKey='OPPORTUNITIES'>
        <OpportunitiesPage />
    </PortalPage>
);

const VaultsPortalPage = () => (
    <PortalPage titleKey='VAULTS'>
        <VaultsPage />
    </PortalPage>
);

const SimulatorPortalPage = () => (
    <PortalPage titleKey='SIMULATOR'>
        <SimulatorPage />
    </PortalPage>
);

const SettingsPortalPage = () => (
    <PortalPage titleKey='SETTINGS'>
        <SettingsPage />
    </PortalPage>
);

/** The pages that the portal shows in a frame. They stand beside the layout, because the portal draws the menu around them. */
export const portalRoutes: VspcAppRouteItem[] = [
    { path: PortalPaths.Dashboard, exact: true, component: DashboardPortalPage },
    { path: PortalPaths.Opportunities, exact: true, component: OpportunitiesPortalPage },
    { path: PortalPaths.Vaults, exact: true, component: VaultsPortalPage },
    { path: PortalPaths.Simulator, exact: true, component: SimulatorPortalPage },
    { path: PortalPaths.Settings, exact: true, component: SettingsPortalPage },
];
