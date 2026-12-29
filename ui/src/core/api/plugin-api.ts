/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

import { appMountPath } from '@veeam-vspc/shared/vspc/helpers';

import type { TransportRequestOptions, TransportService } from '@veeam-vspc/shared/generic/core';
import type { BaseRequestData } from '@veeam-vspc/shared/generic/interfaces';

import type {
    DealStage,
    ExportFile,
    MachinePage,
    OperationResult,
    OpportunityPage,
    OpportunityPageRequest,
    Overview,
    PluginSettings,
    PortalMenu,
    ProposalLanguage,
    Simulation,
    SimulationRequest,
    StorageVaultList,
    Tenant,
    VaultPoint,
} from './models';

/**
 * The plugin's own API through the portal's transport, which owns the token and its refresh; a plugin
 * call supplies its own `appMountPath` prefix and turns the configured portal ones off.
 *
 * A failed call rejects with the response body, `{ errors: [{ message, type, code }] }`, and the transport
 * also shows the portal's error dialog for it unless the call says `notShowDefaultError`. The calls here
 * keep the dialog away, because the page that makes them shows the reason itself (`errorMessage` reads it),
 * and an operator should not see one failure twice. A caller with no place of its own to show a failure,
 * such as the grid's data loader, passes `showDefaultError` and leaves the telling to the portal.
 */
const pluginRequest = (showDefaultError: boolean): Partial<TransportRequestOptions> => ({
    skipBaseUrl: true,
    skipRestPrefix: true,
    notShowDefaultError: !showDefaultError,
});

const at = (url: string) => `${appMountPath}${url}`;

export class PluginApi {
    constructor(private readonly transport: TransportService<unknown>) {}

    get<TResponse>(url: string, showDefaultError = false): Promise<TResponse> {
        return this.transport.get<unknown, TResponse>(at(url), undefined, pluginRequest(showDefaultError));
    }

    // The transport intersects every body with its own two optional flags, so the cast happens once
    // here rather than at every call site.
    post<TBody, TResponse>(url: string, body?: TBody, showDefaultError = false): Promise<TResponse> {
        return this.transport.post<TBody, TResponse>(at(url), body as (TBody & BaseRequestData) | undefined, pluginRequest(showDefaultError));
    }

    put<TBody, TResponse>(url: string, body: TBody, showDefaultError = false): Promise<TResponse> {
        return this.transport.put<TBody, TResponse>(at(url), body as TBody & BaseRequestData, pluginRequest(showDefaultError));
    }

    getOverview(): Promise<Overview> {
        return this.get('/api/v1/overview');
    }

    /** Starts to read the data and returns at once. */
    refreshData(): Promise<OperationResult> {
        return this.post('/api/v1/overview/refresh');
    }

    /** `showDefaultError` is for the loader of a grid, which has no place of its own for a failure. */
    getOpportunities(request: OpportunityPageRequest, showDefaultError = false): Promise<OpportunityPage> {
        return this.post('/api/v1/opportunities/page', request, showDefaultError);
    }

    saveDeal(companyUid: string, stage: DealStage, note: string): Promise<OperationResult> {
        return this.put('/api/v1/opportunities/deal', { companyUid, stage, note });
    }

    getTenants(): Promise<{ items: Tenant[] }> {
        return this.get('/api/v1/tenants');
    }

    getMachines(companyUid: string, onlyUncovered: boolean, limit: number): Promise<MachinePage> {
        return this.post('/api/v1/tenants/machines', { companyUid, onlyUncovered, offset: 0, limit });
    }

    getVaults(): Promise<StorageVaultList> {
        return this.get('/api/v1/vaults');
    }

    getVaultHistory(vaultUid: string, days: number): Promise<{ points: VaultPoint[] }> {
        return this.post('/api/v1/vaults/history', { vaultUid, days });
    }

    simulate(request: SimulationRequest): Promise<Simulation> {
        return this.post('/api/v1/simulator/run', request);
    }

    createProposal(simulation: SimulationRequest, language: ProposalLanguage): Promise<ExportFile> {
        return this.post('/api/v1/simulator/proposal', { simulation, language });
    }

    getSettings(): Promise<PluginSettings> {
        return this.get('/api/v1/settings');
    }

    saveSettings(settings: PluginSettings): Promise<PluginSettings> {
        return this.put('/api/v1/settings', settings);
    }

    getPortalMenu(): Promise<PortalMenu> {
        return this.get('/api/v1/settings/menu');
    }

    savePortalMenu(menu: PortalMenu): Promise<PortalMenu> {
        return this.put('/api/v1/settings/menu', menu);
    }

    getAbout(): Promise<{ version: string }> {
        return this.get('/api/v1/about');
    }
}
