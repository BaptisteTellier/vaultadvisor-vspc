import { CHART_COLOR } from '@veeam/components';
import { StatusTypes } from '@veeam-vspc/shared/vspc/helpers';

import type { Coverage, DealStage } from '#/core/api';

export const stages: DealStage[] = ['ToContact', 'Proposed', 'Won', 'Refused'];

export const stageStatus: Record<DealStage, StatusTypes> = {
    ToContact: StatusTypes.Warning,
    Proposed: StatusTypes.Pending,
    Won: StatusTypes.Success,
    Refused: StatusTypes.Disabled,
};

export const coverageColor: Record<Coverage, CHART_COLOR> = {
    Vault: CHART_COLOR.statusSuccess,
    BackupCopy: CHART_COLOR.neutral1,
    ScaleOut: CHART_COLOR.neutral3,
    None: CHART_COLOR.statusWarning,
};

/** A machine of the provider or a reseller belongs to no company. */
export const tenantName = (name: string, fallback: string): string => name || fallback;
