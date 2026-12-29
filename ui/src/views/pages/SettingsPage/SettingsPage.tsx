import React, { useEffect, useState } from 'react';
import { Button, BUTTON_VIEW, Checkbox, Combobox, CONTROL_WIDTH, FieldLayout, INDENT, NOTEBAR_STATUS, NumberInput, STACK_ALIGN, STACK_DIRECTION, StackView, TextInput } from '@veeam/components';
import { Heading, NoteBarSh, PortalSpinner } from '@veeam-vspc/shared/components';
import { useTranslation } from 'react-i18next';

import type { EditionPrice, PluginSettings, VaultEdition } from '#/core/api';

import { usePluginApi } from '#/core/api';
import { dataSelectors } from '#/core/constants';
import { errorMessage } from '#/core/helpers';
import { DataTable, PanelView, ProfileFields, TextWrap } from '#/views/components';

const Intervals = [6, 12, 24, 48, 168];
const Offers: VaultEdition[] = ['Foundation', 'Advanced'];

/** The prices, how a copy is estimated, and when the data is read. */
export const SettingsPage: React.FC = () => {
    const { t } = useTranslation();
    const api = usePluginApi();
    const [settings, setSettings] = useState<PluginSettings>();
    const [busy, setBusy] = useState(false);
    const [note, setNote] = useState<{ status: NOTEBAR_STATUS; text: string }>();
    const fail = (reason: unknown) => setNote({ status: NOTEBAR_STATUS.error, text: errorMessage(reason, t($ => $.REQUEST_FAILED)) });

    useEffect(() => {
        api.getSettings().then(setSettings).catch(fail);
    }, [api]);

    const noteBar = note && (
        <NoteBarSh status={note.status}>
            <TextWrap>{note.text}</TextWrap>
        </NoteBarSh>
    );
    if (!settings) {
        return noteBar ?? <PortalSpinner />;
    }

    const change = (changes: Partial<PluginSettings>) => setSettings({ ...settings, ...changes });
    const save = () => {
        setBusy(true);
        setNote(undefined);
        api.saveSettings(settings)
            .then(saved => {
                setSettings(saved);
                setNote({ status: NOTEBAR_STATUS.success, text: t($ => $.SETTINGS_SAVED) });
            })
            .catch(fail)
            .finally(() => setBusy(false));
    };

    // The service counts in cents, and a person does not.
    const amount = (price: EditionPrice, key: 'cost' | 'price') => (
        <NumberInput
            key={key}
            value={price[key] / 100}
            minValue={0}
            maxValue={1_000_000}
            allowDecimal
            width={CONTROL_WIDTH.xs}
            onChange={value => change({ prices: settings.prices.map(item => (item.edition === price.edition ? { ...item, [key]: Math.round((value ?? 0) * 100) } : item)) })}
        />
    );

    return (
        <StackView
            direction={STACK_DIRECTION.column}
            align={STACK_ALIGN.fill}
        >
            <PanelView>
                <Heading
                    level={2}
                    trailer={INDENT.s}
                >
                    {t($ => $.PRICES)}
                </Heading>
                <TextWrap>{t($ => $.PRICES_HINT)}</TextWrap>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 16 }}>
                    <FieldLayout label={t($ => $.CURRENCY)}>
                        <TextInput
                            value={settings.currency}
                            maxLength={3}
                            width={CONTROL_WIDTH.xs}
                            onChange={currency => change({ currency })}
                        />
                    </FieldLayout>
                    <FieldLayout label={t($ => $.PROVIDER_NAME)}>
                        <TextInput
                            value={settings.providerName}
                            maxLength={100}
                            width={CONTROL_WIDTH.m}
                            onChange={providerName => change({ providerName })}
                        />
                    </FieldLayout>
                </div>
                <div
                    data-selector-id={dataSelectors.settings.prices}
                    style={{ maxWidth: 720 }}
                >
                    <DataTable
                        label={t($ => $.PRICES)}
                        columns={[t($ => $.EDITION), t($ => $.YOUR_COST), t($ => $.SALE_PRICE)].map(title => ({ title, numeric: false }))}
                        rows={settings.prices.map(price => [price.edition, amount(price, 'cost'), amount(price, 'price')])}
                    />
                </div>
            </PanelView>
            <PanelView>
                <Heading
                    level={2}
                    trailer={INDENT.s}
                >
                    {t($ => $.ESTIMATES)}
                </Heading>
                <TextWrap>{t($ => $.ESTIMATES_HINT)}</TextWrap>
                <FieldLayout label={t($ => $.EDITION)}>
                    <Combobox
                        data={Offers}
                        valueGetter={item => item}
                        textGetter={item => item}
                        value={settings.offerEdition}
                        onChange={offerEdition => offerEdition && change({ offerEdition })}
                        width={CONTROL_WIDTH.s}
                    />
                </FieldLayout>
                <ProfileFields
                    value={settings.sizing}
                    onChange={sizing => change({ sizing })}
                />
            </PanelView>
            <PanelView>
                <Heading
                    level={2}
                    trailer={INDENT.s}
                >
                    {t($ => $.DATA_AND_ALARMS)}
                </Heading>
                <Checkbox
                    checked={settings.scheduleEnabled}
                    onChange={scheduleEnabled => change({ scheduleEnabled })}
                >
                    {t($ => $.READ_ON_SCHEDULE)}
                </Checkbox>
                <FieldLayout label={t($ => $.INTERVAL)}>
                    <Combobox
                        data={Intervals.includes(settings.intervalHours) ? Intervals : [...Intervals, settings.intervalHours].sort((a, b) => a - b)}
                        valueGetter={hours => hours}
                        textGetter={hours => t($ => $.EVERY_HOURS, { count: hours })}
                        value={settings.intervalHours}
                        onChange={intervalHours => intervalHours && change({ intervalHours })}
                        width={CONTROL_WIDTH.s}
                    />
                </FieldLayout>
                <Checkbox
                    checked={settings.raiseAlarms}
                    onChange={raiseAlarms => change({ raiseAlarms })}
                >
                    {t($ => $.RAISE_ALARMS)}
                </Checkbox>
                <FieldLayout label={t($ => $.QUOTA_LIMIT)}>
                    <NumberInput
                        value={settings.quotaWarnPercent}
                        minValue={1}
                        maxValue={100}
                        width={CONTROL_WIDTH.xs}
                        onChange={value => change({ quotaWarnPercent: value ?? 0 })}
                    />
                </FieldLayout>
                {noteBar}
                <div>
                    <Button
                        view={BUTTON_VIEW.primary}
                        disabled={busy}
                        onClick={save}
                    >
                        {t($ => $.SAVE)}
                    </Button>
                </div>
            </PanelView>
        </StackView>
    );
};
