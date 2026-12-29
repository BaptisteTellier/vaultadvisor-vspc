/**
 * Copyright © Veeam Software Group GmbH.
 */

// NOTICE: This file contains code generated or modified with AI assistance.

export const defaultVitestConfig = {
    dangerouslyIgnoreUnhandledErrors: true,
    // The UI kit is thousands of modules. Without the cache every run transforms them again, for about two minutes.
    experimental: { fsModuleCache: true },
    environment: 'jsdom',
    globals: true,
    setupFiles: './test-helpers/vitest-setup.js',
    server: {
        deps: {
            fallbackCJS: true,
            inline: ['@veeam'],
        },
    },
};
