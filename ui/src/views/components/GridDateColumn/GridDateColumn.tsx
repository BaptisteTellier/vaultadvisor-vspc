/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

import { DateColumn, useGlobalAppData } from '@veeam-vspc/shared/components';
import { observer } from 'mobx-react-lite';

import type { DateColumnProps } from '@veeam-vspc/shared/components';

export interface GridDateColumnProps extends Partial<DateColumnProps> {
    value: DateColumnProps['value'];
}

/**
 * A timestamp in a grid cell, in the portal's own date and time format, read from global app data
 * here rather than at every call site.
 */
export const GridDateColumn = observer(({ value, ...restProps }: GridDateColumnProps) => {
    const { formats } = useGlobalAppData();

    return (
        <DateColumn
            {...restProps}
            value={value}
            shortDateFormat={formats.netShortDate}
            shortTimeFormat={formats.netShortTime}
        />
    );
});
