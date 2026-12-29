/** The models of the service (dotnet, WebUi/spec/swagger.json). Sizes are bytes and amounts are cents. */

export type VaultEdition = 'Unknown' | 'Foundation' | 'Advanced' | 'Archive';
export type DealStage = 'ToContact' | 'Proposed' | 'Won' | 'Refused';
export type Coverage = 'Vault' | 'BackupCopy' | 'ScaleOut' | 'None';
export type MachineKind = 'VirtualMachine' | 'Computer';
export type ProposalLanguage = 'English' | 'French';
export type OpportunitySort = 'MonthlyPrice' | 'CompanyName' | 'Uncovered' | 'EstimatedBytes';

export interface PagingInfo {
    total: number;
    offset: number;
    limit: number;
}

export interface OperationResult {
    succeeded: boolean;
    message: string;
}

export interface CollectionState {
    running: boolean;
    error: string;
    dataAt?: string;
    /** Whether VSPC is connected to Veeam Data Cloud Vault. Missing until it was asked. */
    vaultConnected?: boolean;
    vaultMessage: string;
    /** Why no machine is measured, or empty. */
    measureMessage: string;
}

export interface Overview {
    collection: CollectionState;
    currency: string;
    pricesSet: boolean;
    tenants: number;
    tenantsUncovered: number;
    machines: number;
    machinesUncovered: number;
    coverage: { coverage: Coverage; machines: number }[];
    openTenants: number;
    openBytes: number;
    openMonthlyCost: number;
    openMonthlyPrice: number;
    wonTenants: number;
    vaults: number;
    vaultBytes: number;
    vaultMonthlyCost: number;
    vaultMonthlyPrice: number;
    vaultsAtRisk: StorageVault[];
    top: Opportunity[];
}

export interface Opportunity {
    companyUid: string;
    companyName: string;
    machines: number;
    uncovered: number;
    sourceBytes: number;
    backupBytes: number;
    /** How many of the uncovered machines are measured from their restore points. The others are estimated. */
    measured: number;
    estimatedBytes: number;
    monthlyCost: number;
    monthlyPrice: number;
    stage: DealStage;
    note: string;
    updatedAt?: string;
    updatedBy: string;
}

export interface OpportunityPageRequest {
    search?: string;
    stages?: DealStage[];
    sortBy?: OpportunitySort;
    sortDescending?: boolean;
    offset?: number;
    limit?: number;
}

export interface OpportunityPage {
    items: Opportunity[];
    paging: PagingInfo;
    currency: string;
}

export interface Machine {
    uid: string;
    kind: MachineKind;
    name: string;
    serverName: string;
    sourceBytes: number;
    backupBytes: number;
    coverage: Coverage;
    lastBackupAt?: string;
    /** The last full and the increment of a day. Missing for a machine that is not measured. */
    fullBytes?: number;
    dailyBytes?: number;
}

export interface MachinePage {
    items: Machine[];
    paging: PagingInfo;
}

export interface Tenant {
    companyUid: string;
    companyName: string;
    machines: number;
    uncovered: number;
}

export interface StorageVault {
    uid: string;
    name: string;
    tenantName: string;
    companyName: string;
    edition: VaultEdition;
    platform: string;
    location: string;
    quotaBytes?: number;
    quotaEnforced: boolean;
    consumedBytes: number;
    usedPercent?: number;
    /** Missing while there are too few days for a trend. */
    bytesPerDay?: number;
    fullOn?: string;
    subscriptionStatus: string;
    monthlyCost: number;
    monthlyPrice: number;
    atRisk: boolean;
}

export interface StorageVaultList {
    items: StorageVault[];
    currency: string;
    collection: CollectionState;
}

export interface VaultPoint {
    day: string;
    consumedBytes: number;
}

export interface SizingProfile {
    retentionDays: number;
    weekly: number;
    monthly: number;
    yearly: number;
    blockGenerationDays: number;
    changePercent: number;
    reductionPercent: number;
    growthPercent: number;
}

export interface SimulationRequest {
    companyUid: string;
    /** Without machines: all of the tenant that have no second copy. */
    machineUids?: string[];
    edition: VaultEdition;
    months: number;
    profile: SizingProfile;
}

export interface Simulation {
    machines: number;
    measured: number;
    sourceBytes: number;
    /** What the copy of the first month is made of. */
    parts: { full: number; daily: number; longer: number; immutability: number };
    months: { month: number; bytes: number; cost: number; price: number }[];
    totalCost: number;
    totalPrice: number;
    currency: string;
    pricesSet: boolean;
}

export interface ExportFile {
    fileName: string;
    contentType: string;
    content: string;
}

export interface EditionPrice {
    edition: VaultEdition;
    cost: number;
    price: number;
}

export interface PluginSettings {
    scheduleEnabled: boolean;
    intervalHours: number;
    raiseAlarms: boolean;
    quotaWarnPercent: number;
    currency: string;
    prices: EditionPrice[];
    offerEdition: VaultEdition;
    sizing: SizingProfile;
    providerName: string;
}

export interface PortalMenu {
    dashboard: boolean;
    opportunities: boolean;
    vaults: boolean;
    simulator: boolean;
    settings: boolean;
}
