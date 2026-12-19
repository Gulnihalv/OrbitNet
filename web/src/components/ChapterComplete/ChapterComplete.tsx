import { useTranslation } from 'react-i18next';
import { Button } from '../Button/Button';
import { ChapterMeter } from '../ChapterMeter/ChapterMeter';
import { Planet, type PlanetPalette } from '../Planet/Planet';
import styles from './ChapterComplete.module.css';

interface ChapterCompleteProps {
    number: number;
    name: string;
    text: string;
    palette: PlanetPalette;
    seed: number;
    /** Bu bölümden kazanılan puan; sunucudan gelir. */
    points: number;
    progress?: { done: number; total: number };
    next: { label: string; to: string };
    onSkip: () => void;
}

/** Kısa sahne: kullanıcıyı bekletmez, "Geç" her zaman vardır. */
export function ChapterComplete({
    number,
    name,
    text,
    palette,
    seed,
    points,
    progress,
    next,
    onSkip,
}: ChapterCompleteProps) {
    const { t } = useTranslation();

    return (
        <section className={styles.scene} role="status">
            <Planet palette={palette} seed={seed} state="bitti" size={160} />
            <span className={styles.label}>{t('complete.eyebrow', { number })}</span>
            <h2 className={styles.title}>{name}</h2>
            <p className={styles.text}>{text}</p>
            {points > 0 && <p className={styles.points}>{t('complete.points', { points })}</p>}
            {progress && <ChapterMeter {...progress} />}
            <div className={styles.actions}>
                <Button to={next.to} onClick={onSkip}>
                    {next.label}
                </Button>
                <Button variant="sessiz" onClick={onSkip}>
                    {t('app.skip')}
                </Button>
            </div>
        </section>
    );
}
