import React, { useCallback, useState } from 'react';
import {
    Button,
    BUTTON_VIEW,
    CHART_SIZE,
    ChartTableLegend,
    designTokens,
    DonutChart,
    INDENT,
    LinkButton,
    NOTEBAR_STATUS,
    STACK_ALIGN,
    STACK_DIRECTION,
    STACK_DISTRIBUTION,
    STACK_GAP,
    StackView,
    Text,
    TEXT_SIZE,
    TEXT_WEIGHT,
    Widget,
} from '@veeam/components';
import { NoteBarSh, PortalSpinner } from '@veeam-vspc/shared/components';
import { getStatusIcon, StatusTypes } from '@veeam-vspc/shared/vspc/helpers';
import { useTranslation } from 'react-i18next';
import { useLocation, useNavigate } from 'react-router-dom';
import styled from 'styled-components';

import { pageAddress } from '#/configs/enums';
import { usePluginApi } from '#/core/api';
import { dataSelectors } from '#/core/constants';
import { bytesText, coverageColor, dayText, errorMessage, moneyText, tenantName } from '#/core/helpers';
import { usePolledResource } from '#/core/hooks';
import { GridDateColumn, TextWrap } from '#/views/components';

const SlowRefresh = 60_000;
const FastRefresh = 4_000;

const Page = styled.div`
    display: flex;
    flex-direction: column;
    gap: ${designTokens.spacingS8.getVar()};
`;

const Tiles = styled.div<{ $width: number }>`
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(${({ $width }) => $width}px, 1fr));
    gap: ${designTokens.spacingS8.getVar()};
`;

const Tile = styled.div`
    padding: ${designTokens.spacingM16.getVar()};
    background-color: ${designTokens.colorBackgroundDefaultTertiary.getVar()};
    border-radius: ${designTokens.widgetBorderRadius.getVar()};
`;

/** Who has no second copy, what that is worth, and which vaults need a look. */
export const DashboardPage: React.FC = () => {
    const { t } = useTranslation();
    const api = usePluginApi();
    const navigate = useNavigate();
    const { pathname } = useLocation();
    const [running, setRunning] = useState(false);
    const [version, setVersion] = useState(0);
    const [note, setNote] = useState<{ status: NOTEBAR_STATUS; text: string }>();
    const load = useCallback(
        () =>
            api.getOverview().then(overview => {
                setRunning(overview.collection.running);
                return overview;
            }),
        [api, version],
    );
    const { data, failed } = usePolledResource(load, running ? FastRefresh : SlowRefresh);
    const open = (page: 'Opportunities' | 'Vaults' | 'Settings') => void navigate(pageAddress(page, pathname));

    const refresh = () =>
        api
            .refreshData()
            .then(result => {
                setNote({ status: NOTEBAR_STATUS.info, text: result.message });
                setRunning(true);
                setVersion(value => value + 1);
            })
            .catch(reason => setNote({ status: NOTEBAR_STATUS.error, text: errorMessage(reason, t($ => $.REQUEST_FAILED)) }));

    if (!data) {
        return failed ? <NoteBarSh status={NOTEBAR_STATUS.error}>{t($ => $.REQUEST_FAILED)}</NoteBarSh> : <PortalSpinner />;
    }

    const { collection, currency } = data;
    const money = (cents: number) => (data.pricesSet ? moneyText(cents, currency) : '-');
    const figures: { label: string; value: string; hint?: string; status?: StatusTypes }[] = [
        {
            label: t($ => $.TENANTS_WITHOUT_COPY),
            value: `${data.tenantsUncovered}`,
            hint: t($ => $.OF_TOTAL, { total: data.tenants }),
            status: data.tenantsUncovered > 0 ? StatusTypes.Warning : StatusTypes.Success,
        },
        { label: t($ => $.MACHINES_WITHOUT_COPY), value: `${data.machinesUncovered}`, hint: t($ => $.OF_TOTAL, { total: data.machines }) },
        { label: t($ => $.STORAGE_TO_PROPOSE), value: bytesText(data.openBytes), hint: t($ => $.IN_OPEN_OPPORTUNITIES, { count: data.openTenants }) },
        { label: t($ => $.POSSIBLE_REVENUE), value: money(data.openMonthlyPrice), hint: t($ => $.PER_MONTH) },
        { label: t($ => $.POSSIBLE_MARGIN), value: money(data.openMonthlyPrice - data.openMonthlyCost), hint: t($ => $.PER_MONTH) },
        { label: t($ => $.STORED_IN_VAULTS), value: collection.vaultConnected ? bytesText(data.vaultBytes) : '-', hint: t($ => $.VAULTS_COUNT, { count: data.vaults }) },
    ];
    const names = { Vault: t($ => $.COVERAGE_VAULT), BackupCopy: t($ => $.COVERAGE_COPY), ScaleOut: t($ => $.COVERAGE_SCALE_OUT), None: t($ => $.COVERAGE_NONE) };
    const slices = data.coverage.map(({ coverage, machines }) => ({ label: names[coverage], count: machines, color: coverageColor[coverage] }));

    return (
        <Page>
            {failed && <NoteBarSh status={NOTEBAR_STATUS.error}>{t($ => $.REQUEST_FAILED)}</NoteBarSh>}
            {note && (
                <NoteBarSh status={note.status}>
                    <TextWrap>{note.text}</TextWrap>
                </NoteBarSh>
            )}
            {collection.error && (
                <NoteBarSh status={NOTEBAR_STATUS.warning}>
                    <TextWrap>{collection.error}</TextWrap>
                </NoteBarSh>
            )}
            {collection.measureMessage && (
                <NoteBarSh status={NOTEBAR_STATUS.warning}>
                    <TextWrap>{collection.measureMessage}</TextWrap>
                </NoteBarSh>
            )}
            {!data.pricesSet && (
                <NoteBarSh status={NOTEBAR_STATUS.info}>
                    <StackView gap={STACK_GAP.s}>
                        <TextWrap>{t($ => $.ENTER_PRICES)}</TextWrap>
                        <LinkButton onClick={() => open('Settings')}>{t($ => $.OPEN_PAGE, { page: t($ => $.SETTINGS) })}</LinkButton>
                    </StackView>
                </NoteBarSh>
            )}

            <StackView
                gap={STACK_GAP.m}
                align={STACK_ALIGN.center}
            >
                <Button
                    view={BUTTON_VIEW.secondary}
                    disabled={collection.running}
                    onClick={() => void refresh()}
                >
                    {collection.running ? t($ => $.READING_DATA) : t($ => $.READ_DATA_NOW)}
                </Button>
                <Text>{collection.dataAt ? t($ => $.DATA_FROM) : t($ => $.NO_DATA_YET)}</Text>
                {collection.dataAt && <GridDateColumn value={collection.dataAt} />}
            </StackView>

            <Tiles
                $width={190}
                data-selector-id={dataSelectors.dashboard.figures}
            >
                {figures.map(figure => (
                    <Tile key={figure.label}>
                        <TextWrap>{figure.label}</TextWrap>
                        <StackView
                            gap={STACK_GAP.s}
                            align={STACK_ALIGN.center}
                        >
                            {figure.status && getStatusIcon(figure.status)}
                            <Text
                                size={TEXT_SIZE.xl}
                                weight={TEXT_WEIGHT.semiBold}
                            >
                                {figure.value}
                            </Text>
                        </StackView>
                        {figure.hint && <TextWrap>{figure.hint}</TextWrap>}
                    </Tile>
                ))}
            </Tiles>

            <Tiles $width={340}>
                <Widget
                    title={t($ => $.SECOND_COPY_OF_MACHINES)}
                    noData={data.machines === 0}
                    emptyWidgetTitle={t($ => $.NO_DATA_TO_DISPLAY)}
                >
                    <StackView
                        gap={STACK_GAP.l}
                        align={STACK_ALIGN.center}
                        distribution={STACK_DISTRIBUTION.center}
                        spaceAll={INDENT.m}
                    >
                        <DonutChart
                            size={CHART_SIZE.l}
                            hasTooltip
                            totalLabel={`${t($ => $.MACHINES)}:`}
                            data={slices}
                            accessibility={{ description: t($ => $.SECOND_COPY_OF_MACHINES) }}
                            style={{ flexShrink: 0 }}
                        />
                        <ChartTableLegend
                            data={slices}
                            texts={{ name: t($ => $.SECOND_COPY), value: t($ => $.MACHINES) }}
                        />
                    </StackView>
                </Widget>

                <Widget
                    title={t($ => $.LARGEST_OPPORTUNITIES)}
                    noData={data.top.length === 0}
                    emptyWidgetTitle={collection.dataAt ? t($ => $.NO_OPPORTUNITIES) : t($ => $.NO_DATA_YET)}
                >
                    <StackView
                        direction={STACK_DIRECTION.column}
                        gap={STACK_GAP.s}
                        align={STACK_ALIGN.fill}
                        spaceAll={INDENT.s}
                    >
                        {data.top.map(item => (
                            <StackView
                                key={item.companyUid}
                                distribution={STACK_DISTRIBUTION.between}
                                gap={STACK_GAP.m}
                            >
                                <TextWrap>{`${tenantName(item.companyName, t($ => $.NO_COMPANY))} (${t($ => $.MACHINES_COUNT, { count: item.uncovered })})`}</TextWrap>
                                <Text weight={TEXT_WEIGHT.semiBold}>{data.pricesSet ? `${bytesText(item.estimatedBytes)}, ${money(item.monthlyPrice)}` : bytesText(item.estimatedBytes)}</Text>
                            </StackView>
                        ))}
                        <LinkButton onClick={() => open('Opportunities')}>{t($ => $.OPEN_PAGE, { page: t($ => $.OPPORTUNITIES) })}</LinkButton>
                    </StackView>
                </Widget>

                <Widget
                    title={t($ => $.VAULTS_TO_LOOK_AT)}
                    noData={data.vaultsAtRisk.length === 0}
                    emptyWidgetTitle={collection.vaultConnected ? t($ => $.NO_VAULT_AT_RISK) : t($ => $.VAULT_NOT_CONNECTED)}
                    emptyWidgetText={collection.vaultMessage || undefined}
                >
                    <StackView
                        direction={STACK_DIRECTION.column}
                        gap={STACK_GAP.s}
                        align={STACK_ALIGN.fill}
                        spaceAll={INDENT.s}
                    >
                        {data.vaultsAtRisk.map(vault => (
                            <StackView
                                key={vault.uid}
                                distribution={STACK_DISTRIBUTION.between}
                                gap={STACK_GAP.m}
                            >
                                <TextWrap>{vault.name}</TextWrap>
                                <Text weight={TEXT_WEIGHT.semiBold}>
                                    {[vault.usedPercent !== undefined && `${vault.usedPercent}%`, vault.fullOn && t($ => $.FULL_ON, { day: dayText(vault.fullOn) })].filter(Boolean).join(', ')}
                                </Text>
                            </StackView>
                        ))}
                        <LinkButton onClick={() => open('Vaults')}>{t($ => $.OPEN_PAGE, { page: t($ => $.VAULTS) })}</LinkButton>
                    </StackView>
                </Widget>
            </Tiles>
        </Page>
    );
};
