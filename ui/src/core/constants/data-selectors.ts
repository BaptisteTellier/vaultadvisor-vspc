/** The `data-selector-id` of the parts of a page that a UI test looks for. It never carries a translated text. */
export const dataSelectors = {
    start: { menu: 'vaultadvisor-start-menu' },
    dashboard: { figures: 'vaultadvisor-dashboard-figures' },
    opportunities: { grid: 'vaultadvisor-opportunities-grid', panel: 'vaultadvisor-opportunity-panel' },
    vaults: { table: 'vaultadvisor-vaults-table' },
    simulator: { result: 'vaultadvisor-simulator-result' },
    settings: { prices: 'vaultadvisor-settings-prices' },
} as const;
