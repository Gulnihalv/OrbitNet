import { useTranslation } from 'react-i18next';
import { cx } from '../../lib/cx';
import styles from './Badge.module.css';

const HEXAGON = '24,3 43,14 43,34 24,45 5,34 5,14';

/** İç simgeler; bilinmeyen bir rozet yalnızca altıgen olarak çizilir. */
const SYMBOLS: Record<string, string> = {
    'ilk-inis': 'M18 34V14l14 5-14 5',
    'tam-quiz': 'M15 25l6 6 12-13',
};

interface BadgeProps {
    kind: string;
    label: string;
    earned: boolean;
}

/** Rozet adı olmadan gösterilmez. Kazanılmamışı kesikli konturdur. */
export function Badge({ kind, label, earned }: BadgeProps) {
    const { t } = useTranslation();

    return (
        <div className={cx(styles.badge, earned && styles.earned, styles[kind])}>
            <svg width={48} height={48} viewBox="0 0 48 48" aria-hidden="true">
                <polygon className={styles.shape} points={HEXAGON} />
                {earned && <path className={styles.symbol} d={SYMBOLS[kind]} />}
            </svg>
            <span>{label}</span>
            {!earned && <span className="sr-only">{t('journal.notEarned')}</span>}
        </div>
    );
}
