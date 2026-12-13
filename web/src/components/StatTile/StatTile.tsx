import { cx } from '../../lib/cx';
import styles from './StatTile.module.css';

interface StatTileProps {
    label: string;
    /** Biçimlenmiş metin; bileşen yuvarlamaz, birim eklemez. */
    value: string;
    tone?: 'kum' | 'yesil' | 'mono';
}

export function StatTile({ label, value, tone }: StatTileProps) {
    return (
        <div className={styles.tile}>
            <span className={styles.label}>{label}</span>
            <span className={cx(styles.value, tone && styles[tone])}>{value}</span>
        </div>
    );
}
