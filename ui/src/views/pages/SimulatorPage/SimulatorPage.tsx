import React, { useEffect, useState } from 'react';
import {
    Button,
    BUTTON_VIEW,
    CHART_COLOR,
    Checkbox,
    Combobox,
    CONTROL_WIDTH,
    createSearchableControl,
    FieldLayout,
    INDENT,
    LineChart,
    NOTEBAR_STATUS,
    STACK_ALIGN,
    STACK_DIRECTION,
    STACK_GAP,
    StackView,
    Text,
    TEXT_WEIGHT,
} from '@veeam/components';
import { Heading, NoteBarSh, PortalSpinner } from '@veeam-vspc/shared/components';
import { useTranslation } from 'react-i18next';
import { useLocation } from 'react-router-dom';

import type { MachinePage, ProposalLanguage, Simulation, SimulationRequest, SizingProfile, Tenant, VaultEdition } from '#/core/api';

import { usePluginApi } from '#/core/api';
import { dataSelectors } from '#/core/constants';
import { bytesText, downloadBase64, errorMessage, moneyText, tenantName } from '#/core/helpers';
import { DataTable, PanelView, ProfileFields, TextWrap } from '#/views/components';

const Horizons = [12, 24, 36, 60];
const Editions: VaultEdition[] = ['Foundation', 'Advanced'];
const Languages: ProposalLanguage[] = ['English', 'French'];
const MaxMachines = 500;
const Terabyte = 1024 ** 4;

/** What a copy of the machines of one tenant would hold and cost over the years, and the proposal for the tenant. */
export const SimulatorPage: React.FC = () => {
    const { t } = useTranslation();
    const api = usePluginApi();
    const { search } = useLocation();
    const [tenants, setTenants] = useState<Tenant[]>();
    const [companyUid, setCompanyUid] = useState<string | undefined>(() => new URLSearchParams(search).get('tenant') ?? undefined);
    const [machines, setMachines] = useState<MachinePage>();
    const [chosen, setChosen] = useState<ReadonlySet<string>>();
    const [edition, setEdition] = useState<VaultEdition>('Foundation');
    const [profile, setProfile] = useState<SizingProfile>();
    const [months, setMonths] = useState(36);
    const [language, setLanguage] = useState<ProposalLanguage>('English');
    const [result, setResult] = useState<Simulation>();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const fail = (reason: unknown) => setError(errorMessage(reason, t($ => $.REQUEST_FAILED)));

    useEffect(() => {
        api.getTenants()
            .then(({ items }) => setTenants(items))
            .catch(fail);
        api.getSettings()
            .then(settings => {
                setProfile(settings.sizing);
                setEdition(settings.offerEdition);
            })
            .catch(fail);
    }, [api]);

    useEffect(() => {
        let active = true;
        setMachines(undefined);
        setChosen(undefined);
        if (companyUid) {
            api.getMachines(companyUid, false, MaxMachines)
                .then(page => active && setMachines(page))
                .catch(reason => active && fail(reason));
        }

        return () => {
            active = false;
        };
    }, [api, companyUid]);

    // A result that does not belong to what is on the screen would end up in a proposal.
    useEffect(() => setResult(undefined), [companyUid, chosen, edition, profile, months]);

    const request: SimulationRequest | undefined = companyUid && profile ? { companyUid, machineUids: chosen && [...chosen], edition, months, profile } : undefined;
    const run = (action: () => Promise<void>) => {
        setBusy(true);
        setError('');
        action()
            .catch(fail)
            .finally(() => setBusy(false));
    };

    const toggle = (uid: string, checked: boolean) => {
        const next = new Set(chosen);
        if (checked) {
            next.add(uid);
        } else {
            next.delete(uid);
        }

        setChosen(next);
    };

    const tenant = tenants?.find(item => item.companyUid === companyUid);
    const coverage = { Vault: t($ => $.COVERAGE_VAULT), BackupCopy: t($ => $.COVERAGE_COPY), ScaleOut: t($ => $.COVERAGE_SCALE_OUT), None: t($ => $.COVERAGE_NONE) };
    const money = (cents: number) => (result?.pricesSet ? moneyText(cents, result.currency) : '-');

    return (
        <StackView
            direction={STACK_DIRECTION.column}
            align={STACK_ALIGN.fill}
        >
            <PanelView>
                <TextWrap>{t($ => $.SIMULATOR_INTRO)}</TextWrap>
                {error && (
                    <NoteBarSh status={NOTEBAR_STATUS.error}>
                        <TextWrap>{error}</TextWrap>
                    </NoteBarSh>
                )}
                {(!tenants || !profile) && !error && <PortalSpinner />}
                {tenants?.length === 0 && <TextWrap>{t($ => $.NO_DATA_YET)}</TextWrap>}
                {tenants && profile && (
                    <>
                        <div style={{ display: 'flex', flexWrap: 'wrap', gap: 16 }}>
                            <FieldLayout label={t($ => $.TENANT)}>
                                <Combobox
                                    data={tenants}
                                    valueGetter={item => item.companyUid}
                                    textGetter={item => `${tenantName(item.companyName, t($ => $.NO_COMPANY))} (${item.uncovered} / ${item.machines})`}
                                    value={companyUid}
                                    placeholder={t($ => $.CHOOSE_TENANT)}
                                    controlRenderer={createSearchableControl()}
                                    onChange={setCompanyUid}
                                    width={CONTROL_WIDTH.l}
                                />
                            </FieldLayout>
                            <FieldLayout label={t($ => $.EDITION)}>
                                <Combobox
                                    data={Editions}
                                    valueGetter={item => item}
                                    textGetter={item => item}
                                    value={edition}
                                    onChange={value => value && setEdition(value)}
                                    width={CONTROL_WIDTH.s}
                                />
                            </FieldLayout>
                            <FieldLayout label={t($ => $.OVER)}>
                                <Combobox
                                    data={Horizons}
                                    valueGetter={item => item}
                                    textGetter={item => t($ => $.NUMBER_OF_MONTHS, { count: item })}
                                    value={months}
                                    onChange={value => value && setMonths(value)}
                                    width={CONTROL_WIDTH.s}
                                />
                            </FieldLayout>
                        </div>
                        <ProfileFields
                            value={profile}
                            onChange={setProfile}
                        />
                        {companyUid && (
                            <Checkbox
                                checked={!chosen}
                                onChange={all => setChosen(all ? undefined : new Set(machines?.items.filter(machine => machine.coverage === 'None').map(machine => machine.uid)))}
                            >
                                {t($ => $.ALL_WITHOUT_COPY, { count: tenant?.uncovered ?? 0 })}
                            </Checkbox>
                        )}
                        {chosen && machines && (
                            <>
                                <DataTable
                                    label={t($ => $.MACHINES)}
                                    columns={[
                                        { title: t($ => $.NAME), numeric: false },
                                        { title: t($ => $.SECOND_COPY), numeric: false },
                                        { title: t($ => $.SOURCE_DATA), numeric: true },
                                    ]}
                                    rows={machines.items.map(machine => [
                                        <Checkbox
                                            key='name'
                                            checked={chosen.has(machine.uid)}
                                            onChange={checked => toggle(machine.uid, checked)}
                                        >
                                            {machine.name}
                                        </Checkbox>,
                                        coverage[machine.coverage],
                                        bytesText(machine.sourceBytes),
                                    ])}
                                />
                                {machines.paging.total > machines.items.length && <TextWrap>{t($ => $.LARGEST_SHOWN, { count: machines.items.length, total: machines.paging.total })}</TextWrap>}
                            </>
                        )}
                        <div>
                            <Button
                                view={BUTTON_VIEW.primary}
                                disabled={busy || !request || chosen?.size === 0}
                                onClick={() => request && run(() => api.simulate(request).then(setResult))}
                            >
                                {t($ => $.ESTIMATE)}
                            </Button>
                        </div>
                    </>
                )}
            </PanelView>
            {result && request && (
                <PanelView>
                    <div data-selector-id={dataSelectors.simulator.result}>
                        <Heading
                            level={2}
                            trailer={INDENT.s}
                        >
                            {t($ => $.ESTIMATE_RESULT)}
                        </Heading>
                        <StackView
                            direction={STACK_DIRECTION.column}
                            gap={STACK_GAP.m}
                            align={STACK_ALIGN.fill}
                        >
                            <TextWrap>{t($ => $.ESTIMATE_OF, { count: result.machines, size: bytesText(result.sourceBytes) })}</TextWrap>
                            <TextWrap>{result.measured === result.machines ? t($ => $.MEASURED_ALL) : result.measured === 0 ? t($ => $.MEASURED_NONE) : t($ => $.MEASURED_OF, { measured: result.measured, count: result.machines })}</TextWrap>
                            <DataTable
                                label={t($ => $.FIRST_MONTH)}
                                columns={[t($ => $.FULL_BACKUP), t($ => $.DAILY_POINTS), t($ => $.LONGER_POINTS), t($ => $.IMMUTABILITY_OVERHEAD)].map(title => ({ title, numeric: false }))}
                                rows={[[result.parts.full, result.parts.daily, result.parts.longer, result.parts.immutability].map(bytes => (bytes > 0 ? bytesText(bytes) : '-'))]}
                            />
                            {!result.pricesSet && (
                                <NoteBarSh status={NOTEBAR_STATUS.info}>
                                    <TextWrap>{t($ => $.ENTER_PRICES)}</TextWrap>
                                </NoteBarSh>
                            )}
                            <DataTable
                                label={t($ => $.ESTIMATE_RESULT)}
                                columns={[t($ => $.MONTH_NUMBER), t($ => $.ESTIMATED_COPY), t($ => $.COST_PER_MONTH), t($ => $.REVENUE_PER_MONTH), t($ => $.MARGIN_PER_MONTH)].map((title, index) => ({ title, numeric: index > 0 }))}
                                rows={result.months
                                    .filter(({ month }) => month === 1 || month % 12 === 0)
                                    .map(item => [`${item.month}`, bytesText(item.bytes), money(item.cost), money(item.price), money(item.price - item.cost)])}
                            />
                            <Text weight={TEXT_WEIGHT.semiBold}>
                                {t($ => $.ESTIMATE_TOTAL, { months: result.months.length, price: money(result.totalPrice), margin: money(result.totalPrice - result.totalCost) })}
                            </Text>
                            <LineChart
                                data={result.months.map(item => ({ label: t($ => $.ESTIMATED_COPY_TB), count: Math.round((item.bytes / Terabyte) * 100) / 100, color: CHART_COLOR.neutral1, month: `${item.month}` }))}
                                // The chart finds the place of a point by its text: a number would draw a line at zero.
                                groupGetter={item => item.month}
                                hasTooltip
                                hideMarkers
                                yAxisMin={0}
                                yAxisAllowDecimals
                                accessibility={{ description: t($ => $.ESTIMATED_COPY_TB) }}
                            />
                            <TextWrap>{t($ => $.PROPOSAL_HINT)}</TextWrap>
                            <StackView
                                gap={STACK_GAP.s}
                                align={STACK_ALIGN.end}
                            >
                                <FieldLayout label={t($ => $.LANGUAGE)}>
                                    <Combobox
                                        data={Languages}
                                        valueGetter={item => item}
                                        textGetter={item => (item === 'French' ? 'Français' : 'English')}
                                        value={language}
                                        onChange={value => value && setLanguage(value)}
                                        width={CONTROL_WIDTH.s}
                                    />
                                </FieldLayout>
                                <Button
                                    view={BUTTON_VIEW.primary}
                                    disabled={busy || !result.pricesSet}
                                    onClick={() => run(() => api.createProposal(request, language).then(file => downloadBase64(file.fileName, file.contentType, file.content)))}
                                >
                                    {t($ => $.CREATE_PROPOSAL)}
                                </Button>
                            </StackView>
                        </StackView>
                    </div>
                </PanelView>
            )}
        </StackView>
    );
};
