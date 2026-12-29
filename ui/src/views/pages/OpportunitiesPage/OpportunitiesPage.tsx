import React, { useEffect, useMemo, useRef, useState } from 'react';
import { Combobox, CONTROL_WIDTH, FieldLayout, LinkButton, MODAL_VIEW, STACK_ALIGN, STACK_DIRECTION, StackView, TextInput, useModal } from '@veeam/components';
import { Grid, GridColumnJustify, GridSortDirections, RequestGridSortDirections } from '@veeam-vspc/shared/components';
import { useTranslation } from 'react-i18next';
import { useLocation, useNavigate } from 'react-router-dom';

import type { DealStage, Opportunity, OpportunitySort } from '#/core/api';
import type { GridColumnProps, GridStore } from '@veeam-vspc/shared/components';

import { pageAddress } from '#/configs/enums';
import { usePluginApi } from '#/core/api';
import { dataSelectors } from '#/core/constants';
import { bytesText, moneyText, stages, tenantName } from '#/core/helpers';
import { PanelView, StageCell, TextWrap } from '#/views/components';

import { OpportunityPanel } from './OpportunityPanel';

type Row = Opportunity & { rowKey: string; currency: string };
type Shown = 'open' | 'all' | DealStage;

const sorts: Record<string, OpportunitySort> = { companyName: 'CompanyName', uncovered: 'Uncovered', estimatedBytes: 'EstimatedBytes', monthlyPrice: 'MonthlyPrice' };

/** The tenants with machines that have no second copy, and what a copy of them is worth. */
export const OpportunitiesPage: React.FC = () => {
    const { t } = useTranslation();
    const api = usePluginApi();
    const navigate = useNavigate();
    const { pathname } = useLocation();
    const gridApi = useRef<GridStore<Row, unknown, object>>(undefined);
    const [search, setSearch] = useState('');
    const [shown, setShown] = useState<Shown>('open');

    const filter = useMemo(
        () => ({ search: search.trim() || undefined, stages: shown === 'all' ? undefined : shown === 'open' ? (['ToContact', 'Proposed'] as DealStage[]) : [shown] }),
        [search, shown],
    );

    // The grid reads its loader at every fetch, and does not fetch when it changes.
    const current = useRef(filter);
    current.current = filter;
    const isFirst = useRef(true);
    useEffect(() => {
        if (isFirst.current) {
            isFirst.current = false;
            return undefined;
        }

        const timer = setTimeout(() => gridApi.current?.reloadGrid(), 300);
        return () => clearTimeout(timer);
    }, [filter]);

    const [panel, panelActions] = useModal<Opportunity>({
        view: MODAL_VIEW.sidePanel,
        render: ({ deactivate, data }) =>
            data ? (
                <OpportunityPanel
                    opportunity={data}
                    onSaved={() => gridApi.current?.reloadGrid()}
                    onSimulate={() => {
                        deactivate();
                        void navigate(`${pageAddress('Simulator', pathname)}?tenant=${encodeURIComponent(data.companyUid)}`);
                    }}
                    onClose={deactivate}
                />
            ) : (
                <></>
            ),
    });

    const texts = {
        open: t($ => $.OPEN_OPPORTUNITIES),
        all: t($ => $.ALL),
        ToContact: t($ => $.STAGE_TO_CONTACT),
        Proposed: t($ => $.STAGE_PROPOSED),
        Won: t($ => $.STAGE_WON),
        Refused: t($ => $.STAGE_REFUSED),
    };
    const number = { justify: GridColumnJustify.Right, headerJustify: GridColumnJustify.Right };
    // Without prices an amount would say that the storage is free.
    const money = (cents: number, row: Row) => (row.monthlyPrice > 0 ? moneyText(cents, row.currency) : '-');
    const columns: GridColumnProps<Row>[] = [
        { id: 'companyName', title: t($ => $.TENANT), cell: row => <LinkButton onClick={() => panelActions.activate(row)}>{tenantName(row.companyName, t($ => $.NO_COMPANY))}</LinkButton>, minWidth: 150 },
        { id: 'stage', title: t($ => $.STAGE), cell: row => <StageCell stage={row.stage} />, width: 140, isSortable: false },
        { id: 'uncovered', title: t($ => $.WITHOUT_COPY), cell: row => `${row.uncovered} / ${row.machines}`, width: 190, ...number },
        { id: 'sourceBytes', title: t($ => $.SOURCE_DATA), cell: row => bytesText(row.sourceBytes), width: 135, isSortable: false, ...number },
        { id: 'estimatedBytes', title: t($ => $.ESTIMATED_COPY), cell: row => bytesText(row.estimatedBytes), width: 170, ...number },
        { id: 'measured', title: t($ => $.MEASURED), cell: row => `${row.measured} / ${row.uncovered}`, width: 120, isSortable: false, ...number },
        { id: 'monthlyPrice', title: t($ => $.REVENUE_PER_MONTH), cell: row => money(row.monthlyPrice, row), width: 190, ...number },
        { id: 'margin', title: t($ => $.MARGIN_PER_MONTH), cell: row => money(row.monthlyPrice - row.monthlyCost, row), width: 180, isSortable: false, ...number },
        { id: 'note', title: t($ => $.NOTE), cell: row => row.note || '-', minWidth: 130, isSortable: false },
    ];

    return (
        <StackView
            direction={STACK_DIRECTION.column}
            align={STACK_ALIGN.fill}
        >
            <PanelView>
                <TextWrap>{t($ => $.OPPORTUNITIES_INTRO)}</TextWrap>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 16, alignItems: 'flex-end' }}>
                    <FieldLayout label={t($ => $.SHOW)}>
                        <Combobox
                            data={['open', 'all', ...stages] as Shown[]}
                            valueGetter={item => item}
                            textGetter={item => texts[item]}
                            value={shown}
                            onChange={value => value && setShown(value)}
                            width={CONTROL_WIDTH.m}
                        />
                    </FieldLayout>
                    <FieldLayout label={t($ => $.SEARCH)}>
                        <TextInput
                            value={search}
                            maxLength={125}
                            onChange={setSearch}
                            width={CONTROL_WIDTH.m}
                        />
                    </FieldLayout>
                </div>
            </PanelView>
            <Grid<Row, unknown, object>
                // Keys the saved columns of every user. Never change it after a release.
                stateId='VaultAdvisor.Opportunities'
                data-selector-id={dataSelectors.opportunities.grid}
                api={gridApi}
                columns={columns}
                defaultColumnMinWidth={90}
                initialState={{ sort: { direction: GridSortDirections.Desc, key: 'estimatedBytes' } }}
                accessibility={{ grid: { ariaLabel: t($ => $.OPPORTUNITIES) } }}
                texts={{ empty: t($ => $.NO_OPPORTUNITIES) }}
                data={({ start, limit, sort }) =>
                    api
                        .getOpportunities(
                            { ...current.current, sortBy: sorts[sort?.[0]?.property ?? ''] ?? 'EstimatedBytes', sortDescending: sort?.[0]?.direction !== RequestGridSortDirections.Asc, offset: start, limit },
                            true,
                        )
                        .then(page => ({
                            data: page.items.map(item => ({ ...item, rowKey: item.companyUid, currency: page.currency })),
                            meta: { pagingInfo: { total: page.paging.total } },
                        }))
                }
            />
            {panel}
        </StackView>
    );
};
