import React, { useState } from 'react';
import { designTokens, LinkButton, STACK_ALIGN, STACK_DIRECTION, STACK_GAP, StackView, Text, TEXT_WEIGHT } from '@veeam/components';
import { useTranslation } from 'react-i18next';
import styled from 'styled-components';

export interface DataTableProps {
    label: string;
    columns: { title: string; numeric: boolean }[];
    rows: React.ReactNode[][];
}

const InitialRows = 50;

const Table = styled.table`
    width: 100%;
    border-collapse: collapse;

    th,
    td {
        padding: ${designTokens.spacingXS6.getVar()} ${designTokens.spacingS8.getVar()};
        border-bottom: 1px solid ${designTokens.colorStrokeDefaultDefault.getVar()};
        text-align: left;
        vertical-align: top;
    }

    .numeric {
        text-align: right;
        white-space: nowrap;
    }
`;

const Scroll = styled.div`
    width: 100%;
    overflow-x: auto;
`;

/**
 * A plain table for a report that is read from top to bottom. The grid of the kit has its own height and its own scroll
 * bar, and a dozen of them on one page cannot be read or printed as one document.
 */
export const DataTable: React.FC<DataTableProps> = ({ label, columns, rows }) => {
    const { t } = useTranslation();
    const [all, setAll] = useState(false);

    if (rows.length === 0) {
        return <Text>{t($ => $.NO_DATA_TO_DISPLAY)}</Text>;
    }

    const cell = (value: React.ReactNode) => (typeof value === 'string' || typeof value === 'number' ? <Text style={{ whiteSpace: 'normal' }}>{`${value}`}</Text> : value);

    return (
        <StackView
            direction={STACK_DIRECTION.column}
            gap={STACK_GAP.s}
            align={STACK_ALIGN.start}
        >
            <Scroll>
                <Table aria-label={label}>
                    <thead>
                        <tr>
                            {columns.map((column, index) => (
                                <th
                                    key={index}
                                    scope='col'
                                    className={column.numeric ? 'numeric' : undefined}
                                >
                                    <Text weight={TEXT_WEIGHT.semiBold}>{column.title}</Text>
                                </th>
                            ))}
                        </tr>
                    </thead>
                    <tbody>
                        {(all ? rows : rows.slice(0, InitialRows)).map((row, rowIndex) => (
                            <tr key={rowIndex}>
                                {row.map((value, index) => (
                                    <td
                                        key={index}
                                        className={columns[index].numeric ? 'numeric' : undefined}
                                    >
                                        {cell(value)}
                                    </td>
                                ))}
                            </tr>
                        ))}
                    </tbody>
                </Table>
            </Scroll>
            {!all && rows.length > InitialRows && <LinkButton onClick={() => setAll(true)}>{t($ => $.SHOW_ALL_ROWS, { count: rows.length })}</LinkButton>}
        </StackView>
    );
};
