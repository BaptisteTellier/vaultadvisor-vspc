/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

import React from 'react';
import { StatusColumn, useGlobalLang } from '@veeam-vspc/shared/components';

import type { StatusTypes } from '@veeam-vspc/shared/vspc/helpers';

import type { PluginLang } from '#/configs/languages';

export interface StatusCellProps {
    /** Picks the icon and its colour from the table that every VSPC grid uses. */
    status: StatusTypes;
    text: string;
    /** The reason behind the status. When there is one, the label becomes a link that opens it. */
    message?: string;
}

/**
 * A status cell of a grid. The label is passed as text and never derived from the status value, which
 * is how a boolean once showed as TRUE and FALSE.
 */
export const StatusCell: React.FC<StatusCellProps> = ({ status, text, message }) => {
    const lang = useGlobalLang<PluginLang>();

    return (
        <StatusColumn
            lang={lang}
            status={text}
            statusLiteralValue={status}
            text={text}
            message={message || undefined}
            messageBoxTitle={text}
        />
    );
};
