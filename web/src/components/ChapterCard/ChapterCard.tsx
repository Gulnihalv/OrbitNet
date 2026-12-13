import { useTranslation } from 'react-i18next';
import { cx } from '../../lib/cx';
import { Button } from '../Button/Button';
import { Planet, type PlanetPalette, type PlanetState } from '../Planet/Planet';
import styles from './ChapterCard.module.css';

interface CardAction {
    label: string;
    /** Yoksa eylem kapalıdır. */
    to?: string;
    /** Ekranda tek turuncu eylem olmalı; listede diğerleri ikincildir. */
    variant?: 'birincil' | 'ikincil';
}

interface ChapterCardProps {
    number: number;
    name: string;
    intro?: string;
    /** "2/3 görev · quiz geçildi" */
    progress: string;
    state: PlanetState;
    palette: PlanetPalette;
    seed: number;
    planetSize?: number;
    note?: string;
    action?: CardAction;
    secondary?: CardAction;
}

export function ChapterCard({
    number,
    name,
    intro,
    progress,
    state,
    palette,
    seed,
    planetSize = 120,
    note,
    action,
    secondary,
}: ChapterCardProps) {
    const { t } = useTranslation();

    return (
        <article className={cx(styles.card, styles[state])}>
            <Planet palette={palette} seed={seed} state={state} size={planetSize} />
            <div className={styles.text}>
                <span className={styles.state}>
                    {t('chapters.cardState', { number, state: t(`planetState.${state}`) })}
                </span>
                <h3 className={styles.name}>{name}</h3>
                {intro && <p className={styles.intro}>{intro}</p>}
                <p className={styles.progress}>{progress}</p>
                {note && <p className={styles.note}>{note}</p>}
                {(action || secondary) && (
                    <div className={styles.actions}>
                        {action && (
                            <Button
                                variant={action.to ? (action.variant ?? 'birincil') : 'ikincil'}
                                to={action.to}
                                disabled={!action.to}
                            >
                                {action.label}
                            </Button>
                        )}
                        {secondary && (
                            <Button variant="ikincil" to={secondary.to} disabled={!secondary.to}>
                                {secondary.label}
                            </Button>
                        )}
                    </div>
                )}
            </div>
        </article>
    );
}
