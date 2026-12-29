/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

import React from 'react';
import { designTokens, INDENT, STACK_ALIGN, STACK_DIRECTION, STACK_GAP, StackView, View, VIEW_BG_VIEW } from '@veeam/components';

export interface PanelViewProps {
    children: React.ReactNode;
}

/**
 * The card a non-grid plugin page sits on; the column direction is stated explicitly because
 * `StackView` defaults to row, which lays a whole page out side by side.
 */
export const PanelView: React.FC<PanelViewProps> = ({ children }) => (
    <View
        backgroundView={VIEW_BG_VIEW.neutral}
        spaceAll={INDENT.m}
        indentBottom={INDENT.m}
        style={{ borderRadius: designTokens.widgetBorderRadius.getVar() }}
    >
        <StackView
            direction={STACK_DIRECTION.column} align={STACK_ALIGN.fill}
            gap={STACK_GAP.l}
            style={{ width: '100%' }}
        >
            {children}
        </StackView>
    </View>
);
