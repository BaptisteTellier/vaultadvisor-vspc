/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

import styled from 'styled-components';
import { designTokens, Text, TextProps } from '@veeam/components';
import { FieldLayoutSh, UIElement, FieldLayoutExtendedProps } from '@veeam-vspc/shared/components';

/**
 * A label/value row on a status panel, through `FieldLayoutSh` so the pair gets real label semantics
 * and does not turn invisible in dark mode the way a hand-drawn grid does.
 */
export const CustomFieldLayout = styled(FieldLayoutSh as UIElement<FieldLayoutExtendedProps>)`
    .vm-FieldLabel {
        label {
            max-height: 18px;
            margin-top: 0;
        }
    }

    .vm-FormFieldControl {
        vertical-align: middle;
        padding-left: ${designTokens.spacingL32.getVar()};
    }
`;

/** `Text` wraps to the next line instead of being clipped. For anything an integration can make long. */
export const TextWrap = styled(Text as UIElement<TextProps>)`
    white-space: normal;
`;
