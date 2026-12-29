/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

/**
 * The text of a failed call for the operator. The kit's plugin client rejects with the response body,
 * `{ errors: [{ message, type, code }] }`, and not with an `Error`, so `(reason as Error).message`
 * is `undefined` for a refusal of the service. A thrown `Error` still has its message, and a rejection
 * of any other shape gets `fallback`.
 */
export const errorMessage = (reason: unknown, fallback: string): string => {
    const errors = (reason as { errors?: unknown } | null | undefined)?.errors;

    if (Array.isArray(errors)) {
        const first = (errors as Array<{ message?: unknown } | null>).find(item => typeof item?.message === 'string' && item.message !== '');

        if (first) {
            return first.message as string;
        }
    }

    if (reason instanceof Error && reason.message) {
        return reason.message;
    }

    return fallback;
};
