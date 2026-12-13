import { useTranslation } from 'react-i18next';
import { cx } from '../../lib/cx';
import styles from './ChapterMeter.module.css';

interface ChapterMeterProps {
    done: number;
    total: number;
    /** O anki dilim (quiz içinde). */
    current?: number;
    /** Yalnızca çubuk; sayı sayfada zaten yazıyorsa. */
    bare?: boolean;
    note?: string;
    /** Çubuk bölümden başka bir şey sayıyorsa (quiz soruları). */
    ariaLabel?: string;
}

export function ChapterMeter({ done, total, current, bare, note, ariaLabel }: ChapterMeterProps) {
    const { t } = useTranslation();

    return (
        <div className={styles.meter}>
            {!bare && (
                <div className={styles.top}>
                    <span>{t('meter.label')}</span>
                    <span className={styles.value}>{t('meter.value', { done, total })}</span>
                </div>
            )}
            <div
                className={styles.bar}
                role="img"
                aria-label={ariaLabel ?? t('meter.aria', { done, total })}
                style={{ gridTemplateColumns: `repeat(${total}, minmax(0, 1fr))` }}
            >
                {Array.from({ length: total }, (_, i) => (
                    <span
                        key={i}
                        className={cx(
                            styles.slice,
                            i < done && styles.filled,
                            current === i && styles.current,
                        )}
                    />
                ))}
            </div>
            {note && <p className={styles.note}>{note}</p>}
        </div>
    );
}
