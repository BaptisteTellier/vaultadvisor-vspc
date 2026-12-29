import React, { useEffect, useState } from 'react';
import { ACTION_VIEW, Button, BUTTON_VIEW, Combobox, CONTROL_WIDTH, FieldLayout, FormLayout, NOTEBAR_STATUS, SIDE_PANEL_SIZE, SidePanel, STACK_ALIGN, STACK_DIRECTION, STACK_GAP, StackView, Text, TextareaInput } from '@veeam/components';
import { NoteBarSh, PortalSpinner } from '@veeam-vspc/shared/components';
import { useTranslation } from 'react-i18next';

import type { DealStage, MachinePage, Opportunity } from '#/core/api';

import { usePluginApi } from '#/core/api';
import { dataSelectors } from '#/core/constants';
import { bytesText, errorMessage, stages, tenantName } from '#/core/helpers';
import { DataTable, GridDateColumn, TextWrap } from '#/views/components';

const MaxMachines = 500;

export interface OpportunityPanelProps {
    opportunity: Opportunity;
    onSaved: () => void;
    onSimulate: () => void;
    onClose: () => void;
}

/** The machines behind an opportunity, and where the provider stands with the tenant. */
export const OpportunityPanel: React.FC<OpportunityPanelProps> = ({ opportunity, onSaved, onSimulate, onClose }) => {
    const { t } = useTranslation();
    const api = usePluginApi();
    const [machines, setMachines] = useState<MachinePage>();
    const [stage, setStage] = useState<DealStage>(opportunity.stage);
    const [note, setNote] = useState(opportunity.note);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const fail = (reason: unknown) => setError(errorMessage(reason, t($ => $.REQUEST_FAILED)));

    useEffect(() => {
        api.getMachines(opportunity.companyUid, true, MaxMachines).then(setMachines).catch(fail);
    }, [api, opportunity.companyUid]);

    const save = () => {
        setBusy(true);
        setError('');
        api.saveDeal(opportunity.companyUid, stage, note)
            .then(() => {
                onSaved();
                onClose();
            })
            .catch(reason => {
                fail(reason);
                setBusy(false);
            });
    };

    const texts = { ToContact: t($ => $.STAGE_TO_CONTACT), Proposed: t($ => $.STAGE_PROPOSED), Won: t($ => $.STAGE_WON), Refused: t($ => $.STAGE_REFUSED) };

    return (
        <SidePanel
            title={tenantName(opportunity.companyName, t($ => $.NO_COMPANY))}
            size={SIDE_PANEL_SIZE.l}
            loading={busy}
            onRequestClose={onClose}
            actions={[
                { text: t($ => $.SAVE), view: ACTION_VIEW.primary, onClick: save },
                { text: t($ => $.CLOSE), view: ACTION_VIEW.secondary, onClick: () => onClose() },
            ]}
        >
            <div
                style={{ width: '100%' }}
                data-selector-id={dataSelectors.opportunities.panel}
            >
                <StackView
                    direction={STACK_DIRECTION.column}
                    gap={STACK_GAP.m}
                    align={STACK_ALIGN.fill}
                >
                    {error && (
                        <NoteBarSh status={NOTEBAR_STATUS.error}>
                            <TextWrap>{error}</TextWrap>
                        </NoteBarSh>
                    )}
                    <FormLayout>
                        <FieldLayout label={t($ => $.STAGE)}>
                            <Combobox
                                data={stages}
                                valueGetter={item => item}
                                textGetter={item => texts[item]}
                                value={stage}
                                onChange={value => value && setStage(value)}
                                width={CONTROL_WIDTH.m}
                            />
                        </FieldLayout>
                        <FieldLayout label={t($ => $.NOTE)}>
                            <TextareaInput
                                value={note}
                                maxLength={1000}
                                onChange={event => setNote(event.target.value)}
                            />
                        </FieldLayout>
                    </FormLayout>
                    {opportunity.updatedAt && (
                        <StackView gap={STACK_GAP.s}>
                            <Text>{t($ => $.LAST_CHANGED_BY, { user: opportunity.updatedBy || '-' })}</Text>
                            <GridDateColumn value={opportunity.updatedAt} />
                        </StackView>
                    )}
                    <div>
                        <Button
                            view={BUTTON_VIEW.secondary}
                            onClick={onSimulate}
                        >
                            {t($ => $.ESTIMATE_AND_PROPOSE)}
                        </Button>
                    </div>
                    <TextWrap>{t($ => $.MACHINES_HINT)}</TextWrap>
                    <TextWrap>{t($ => $.MEASURED_HINT)}</TextWrap>
                    {!machines && !error && <PortalSpinner />}
                    {machines && (
                        <DataTable
                            label={t($ => $.MACHINES)}
                            columns={[
                                { title: t($ => $.NAME), numeric: false },
                                { title: t($ => $.TYPE), numeric: false },
                                { title: t($ => $.BACKUP_SERVER), numeric: false },
                                { title: t($ => $.SOURCE_DATA), numeric: true },
                                { title: t($ => $.LAST_FULL), numeric: true },
                                { title: t($ => $.DAILY_INCREMENT), numeric: true },
                                { title: t($ => $.LAST_BACKUP), numeric: false },
                            ]}
                            rows={machines.items.map(machine => [
                                machine.name,
                                machine.kind === 'Computer' ? t($ => $.KIND_COMPUTER) : t($ => $.KIND_VM),
                                machine.serverName || '-',
                                bytesText(machine.sourceBytes),
                                machine.fullBytes === undefined ? t($ => $.ESTIMATED) : bytesText(machine.fullBytes),
                                machine.dailyBytes === undefined ? t($ => $.ESTIMATED) : bytesText(machine.dailyBytes),
                                machine.lastBackupAt ? <GridDateColumn value={machine.lastBackupAt} /> : '-',
                            ])}
                        />
                    )}
                    {machines && machines.paging.total > machines.items.length && <TextWrap>{t($ => $.LARGEST_SHOWN, { count: machines.items.length, total: machines.paging.total })}</TextWrap>}
                </StackView>
            </div>
        </SidePanel>
    );
};
