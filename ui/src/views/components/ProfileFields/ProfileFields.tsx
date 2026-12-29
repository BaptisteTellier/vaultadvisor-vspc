import React from 'react';
import { CONTROL_WIDTH, FieldLayout, NumberInput } from '@veeam/components';
import { useTranslation } from 'react-i18next';

import type { SizingProfile } from '#/core/api';

import { TextWrap } from '../StyledComponents';

/** The immutability of the vault. The service counts at least this long. */
const MinVaultDays = 30;

/** What a copy keeps and how the data behaves. The service checks the values. */
export const ProfileFields: React.FC<{ value: SizingProfile; onChange: (value: SizingProfile) => void }> = ({ value, onChange }) => {
    const { t } = useTranslation();
    const fields: { key: keyof SizingProfile; label: string; max: number; decimal?: boolean }[] = [
        { key: 'retentionDays', label: t($ => $.RETENTION_DAYS), max: 3650 },
        { key: 'weekly', label: t($ => $.WEEKLY_POINTS), max: 520 },
        { key: 'monthly', label: t($ => $.MONTHLY_POINTS), max: 240 },
        { key: 'yearly', label: t($ => $.YEARLY_POINTS), max: 50 },
        { key: 'blockGenerationDays', label: t($ => $.BLOCK_GENERATION), max: 30 },
        { key: 'changePercent', label: t($ => $.DAILY_CHANGE), max: 100, decimal: true },
        { key: 'reductionPercent', label: t($ => $.DATA_REDUCTION), max: 95, decimal: true },
        { key: 'growthPercent', label: t($ => $.YEARLY_GROWTH), max: 200, decimal: true },
    ];

    return (
        <>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 16 }}>
                {fields.map(({ key, label, max, decimal }) => (
                    <FieldLayout
                        key={key}
                        label={label}
                    >
                        <NumberInput
                            value={value[key]}
                            minValue={key === 'retentionDays' ? 1 : key === 'blockGenerationDays' ? 10 : 0}
                            maxValue={max}
                            allowDecimal={decimal}
                            width={CONTROL_WIDTH.xs}
                            onChange={changed => onChange({ ...value, [key]: changed ?? 0 })}
                        />
                    </FieldLayout>
                ))}
            </div>
            {value.retentionDays < MinVaultDays && <TextWrap>{t($ => $.VAULT_MINIMUM)}</TextWrap>}
        </>
    );
};
