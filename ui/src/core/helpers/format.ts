const Units = ['B', 'KB', 'MB', 'GB', 'TB', 'PB'];

/** Units of 1024, as the quota of a vault in the portal. The largest unit that fits, with two digits from TB on. */
export const bytesText = (bytes: number): string => {
    const size = Math.abs(bytes);
    const index = size < 1 ? 0 : Math.min(Units.length - 1, Math.floor(Math.log2(size) / 10));
    return `${(bytes / 1024 ** index).toLocaleString('en-US', { maximumFractionDigits: index >= 4 ? 2 : index >= 3 ? 1 : 0 })} ${Units[index]}`;
};

/** An amount in cents. */
export const moneyText = (cents: number, currency: string): string => `${(cents / 100).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ${currency}`;

export const percentOf = (part: number, whole: number): number => (whole > 0 ? Math.round((part / whole) * 100) : 0);

/** "2026-12-28" for a person. In UTC, so that no time zone moves the day. */
export const dayText = (day: string): string => new Date(`${day}T00:00:00Z`).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });
