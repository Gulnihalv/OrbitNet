const DAY = 86_400_000;
const format = new Intl.RelativeTimeFormat('tr', { numeric: 'auto' });

/** "bugün", "dün", "3 gün önce". Takvim gününe göre. */
export function relativeDay(iso: string, now = new Date()): string {
    const midnight = (date: Date) => new Date(date).setHours(0, 0, 0, 0);
    const days = Math.round((midnight(new Date(iso)) - midnight(now)) / DAY);
    return format.format(days, 'day');
}
