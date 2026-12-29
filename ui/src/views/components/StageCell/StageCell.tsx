import React from 'react';
import { useTranslation } from 'react-i18next';

import type { DealStage } from '#/core/api';

import { stageStatus } from '#/core/helpers';

import { StatusCell } from '../StatusCell';

export const StageCell: React.FC<{ stage: DealStage }> = ({ stage }) => {
    const { t } = useTranslation();
    const texts = { ToContact: t($ => $.STAGE_TO_CONTACT), Proposed: t($ => $.STAGE_PROPOSED), Won: t($ => $.STAGE_WON), Refused: t($ => $.STAGE_REFUSED) };

    return (
        <StatusCell
            status={stageStatus[stage]}
            text={texts[stage]}
        />
    );
};
