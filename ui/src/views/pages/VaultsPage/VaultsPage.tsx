import React, { useCallback } from 'react';
import { CHART_COLOR, CHART_SIZE, LinkButton, MODAL_VIEW, NOTEBAR_STATUS, ProgressChart, STACK_ALIGN, STACK_DIRECTION, STACK_GAP, StackView, useModal } from '@veeam/components';
import { NoteBarSh, PortalSpinner } from '@veeam-vspc/shared/components';
import { StatusTypes } from '@veeam-vspc/shared/vspc/helpers';
import { useTranslation } from 'react-i18next';

import type { StorageVault } from '#/core/api';

import { usePluginApi } from '#/core/api';
import { dataSelectors } from '#/core/constants';
import { bytesText, dayText, moneyText } from '#/core/helpers';
import { usePolledResource } from '#/core/hooks';
import { DataTable, PanelView, StatusCell, TextWrap } from '#/views/components';

import { VaultPanel } from './VaultPanel';

const RefreshInterval = 60_000;

/** The storage vaults that exist, how full they are, and when they will be full. */
export const VaultsPage: React.FC = () => {
    const { t } = useTranslation();
    const api = usePluginApi();
    const load = useCallback(() => api.getVaults(), [api]);
    const { data, failed } = usePolledResource(load, RefreshInterval);
    const [panel, panelActions] = useModal<StorageVault>({
        view: MODAL_VIEW.sidePanel,
        render: ({ deactivate, data: vault }) =>
            vault ? (
                <VaultPanel
                    vault={vault}
                    onClose={deactivate}
                />
            ) : (
                <></>
            ),
    });

    const usage = (vault: StorageVault) =>
        vault.quotaBytes === undefined || vault.usedPercent === undefined ? (
            t($ => $.USED_NO_QUOTA, { used: bytesText(vault.consumedBytes) })
        ) : (
            <StackView
                direction={STACK_DIRECTION.column}
                gap={STACK_GAP.xs}
                align={STACK_ALIGN.fill}
                style={{ minWidth: 180 }}
            >
                <TextWrap>{t($ => $.USED_OF_QUOTA, { used: bytesText(vault.consumedBytes), quota: bytesText(vault.quotaBytes), percent: vault.usedPercent })}</TextWrap>
                <ProgressChart
                    value={Math.min(100, vault.usedPercent)}
                    maxValue={100}
                    size={CHART_SIZE.s}
                    color={vault.atRisk ? CHART_COLOR.statusWarning : CHART_COLOR.statusSuccess}
                />
            </StackView>
        );

    const forecast = (vault: StorageVault) => {
        if (vault.bytesPerDay === undefined) {
            return t($ => $.FORECAST_LATER);
        }

        return vault.fullOn ? dayText(vault.fullOn) : t($ => $.NOT_IN_SIGHT);
    };

    return (
        <PanelView>
            <TextWrap>{t($ => $.VAULTS_INTRO)}</TextWrap>
            {failed && <NoteBarSh status={NOTEBAR_STATUS.error}>{t($ => $.REQUEST_FAILED)}</NoteBarSh>}
            {!data && !failed && <PortalSpinner />}
            {data?.collection.vaultMessage && (
                <NoteBarSh status={data.collection.vaultConnected === false ? NOTEBAR_STATUS.info : NOTEBAR_STATUS.warning}>
                    <TextWrap>{data.collection.vaultMessage}</TextWrap>
                </NoteBarSh>
            )}
            {data && data.items.length === 0 && <TextWrap>{data.collection.dataAt ? t($ => $.NO_VAULTS) : t($ => $.NO_DATA_YET)}</TextWrap>}
            {data && data.items.length > 0 && (
                <div data-selector-id={dataSelectors.vaults.table}>
                    <DataTable
                        label={t($ => $.VAULTS)}
                        columns={[
                            { title: t($ => $.NAME), numeric: false },
                            { title: t($ => $.TENANT), numeric: false },
                            { title: t($ => $.EDITION), numeric: false },
                            { title: t($ => $.LOCATION), numeric: false },
                            { title: t($ => $.USED_SPACE), numeric: false },
                            { title: t($ => $.FULL), numeric: false },
                            { title: t($ => $.REVENUE_PER_MONTH), numeric: true },
                            { title: t($ => $.MARGIN_PER_MONTH), numeric: true },
                            { title: t($ => $.STATUS), numeric: false },
                        ]}
                        rows={data.items.map(vault => [
                            <LinkButton
                                key='name'
                                onClick={() => panelActions.activate(vault)}
                            >
                                {vault.name}
                            </LinkButton>,
                            vault.companyName || vault.tenantName || '-',
                            vault.edition === 'Unknown' ? '-' : vault.edition,
                            [vault.platform, vault.location].filter(Boolean).join(', ') || '-',
                            usage(vault),
                            forecast(vault),
                            vault.monthlyPrice > 0 ? moneyText(vault.monthlyPrice, data.currency) : '-',
                            vault.monthlyPrice > 0 ? moneyText(vault.monthlyPrice - vault.monthlyCost, data.currency) : '-',
                            <StatusCell
                                key='status'
                                status={vault.atRisk ? StatusTypes.Warning : StatusTypes.Success}
                                text={vault.atRisk ? t($ => $.CLOSE_TO_QUOTA) : t($ => $.STATUS_OK)}
                            />,
                        ])}
                    />
                </div>
            )}
            {panel}
        </PanelView>
    );
};
