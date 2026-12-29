import React, { useEffect, useState } from 'react';
import { ACTION_VIEW, CHART_COLOR, LineChart, NOTEBAR_STATUS, SIDE_PANEL_SIZE, SidePanel, STACK_ALIGN, STACK_DIRECTION, STACK_GAP, StackView } from '@veeam/components';
import { NoteBarSh, PortalSpinner } from '@veeam-vspc/shared/components';
import { useTranslation } from 'react-i18next';

import type { StorageVault, VaultPoint } from '#/core/api';

import { usePluginApi } from '#/core/api';
import { bytesText, dayText, errorMessage } from '#/core/helpers';
import { TextWrap } from '#/views/components';

const Days = 90;
const Terabyte = 1024 ** 4;
/** The days that have a label under the chart. More would run into each other. */
const Labels = 6;

/** How much a vault held in the last months. */
export const VaultPanel: React.FC<{ vault: StorageVault; onClose: () => void }> = ({ vault, onClose }) => {
    const { t } = useTranslation();
    const api = usePluginApi();
    const [points, setPoints] = useState<VaultPoint[]>();
    const [error, setError] = useState('');

    useEffect(() => {
        api.getVaultHistory(vault.uid, Days)
            .then(history => setPoints(history.points))
            .catch(reason => setError(errorMessage(reason, t($ => $.REQUEST_FAILED))));
    }, [api, vault.uid]);

    const step = Math.ceil((points?.length ?? 0) / Labels);
    const labelled = new Set(points?.filter((_, index) => index % step === 0).map(point => point.day));

    return (
        <SidePanel
            title={vault.name}
            size={SIDE_PANEL_SIZE.l}
            onRequestClose={onClose}
            actions={[{ text: t($ => $.CLOSE), view: ACTION_VIEW.secondary, onClick: () => onClose() }]}
        >
            <div style={{ width: '100%' }}>
                <StackView
                    direction={STACK_DIRECTION.column}
                    gap={STACK_GAP.m}
                    align={STACK_ALIGN.fill}
                >
                    {error && <NoteBarSh status={NOTEBAR_STATUS.error}>{error}</NoteBarSh>}
                    {!points && !error && <PortalSpinner />}
                    <TextWrap>
                        {vault.bytesPerDay === undefined
                            ? t($ => $.TREND_UNKNOWN)
                            : t($ => $.TREND, { size: `${vault.bytesPerDay > 0 ? '+' : ''}${bytesText(vault.bytesPerDay)}` })}
                    </TextWrap>
                    {points && points.length > 1 && (
                        <LineChart
                            data={points.map(point => ({ label: t($ => $.USED_SPACE_TB), count: Math.round((point.consumedBytes / Terabyte) * 100) / 100, color: CHART_COLOR.neutral1, day: point.day }))}
                            groupGetter={item => item.day}
                            groupLabelFormatter={({ value }) => (labelled.has(`${value}`) ? dayText(`${value}`) : '')}
                            tooltipTitleFormatter={day => dayText(`${day}`)}
                            hasTooltip
                            hideMarkers={points.length > 31}
                            yAxisMin={0}
                            yAxisAllowDecimals
                            accessibility={{ description: t($ => $.USED_SPACE_TB) }}
                        />
                    )}
                    {points && points.length <= 1 && <TextWrap>{t($ => $.HISTORY_STARTS)}</TextWrap>}
                </StackView>
            </div>
        </SidePanel>
    );
};
