import { useTranslation } from 'react-i18next';
import { cx } from '../../lib/cx';
import { QUIZ_PASS_SCORE, QUIZ_QUESTION_COUNT } from '../../lib/points';
import { Button } from '../Button/Button';
import { RetryIcon } from '../Icon/icons';
import { Planet, type PlanetPalette } from '../Planet/Planet';
import styles from './QuizResult.module.css';

interface QuizResultProps {
    state: 'gecti' | 'kaldi' | 'kesildi';
    palette: PlanetPalette;
    seed: number;
    score?: number;
    total?: number;
    points?: number;
    note?: string;
    chapterTo: string;
    onRetry: () => void;
    onSkip: () => void;
}

export function QuizResult({
    state,
    palette,
    seed,
    score = 0,
    total = QUIZ_QUESTION_COUNT,
    points = 0,
    note,
    chapterTo,
    onRetry,
    onSkip,
}: QuizResultProps) {
    const { t } = useTranslation();

    return (
        <section className={cx(styles.result, styles[state])} role="status">
            {state !== 'kesildi' && (
                <Planet
                    palette={palette}
                    seed={seed}
                    size={112}
                    state={state === 'gecti' ? 'bitti' : 'acik'}
                />
            )}
            <div className={styles.text}>
                <span className={styles.label}>
                    {t(state === 'gecti' ? 'result.needed' : 'result.threshold', {
                        pass: QUIZ_PASS_SCORE,
                        total,
                    })}
                </span>
                <h2 className={styles.title}>{t(`result.title.${state}`)}</h2>
                <p className={styles.body}>
                    {state === 'kesildi'
                        ? t('result.interrupted')
                        : t(points > 0 ? 'result.scorePoints' : 'result.score', {
                              score,
                              total,
                              points,
                          })}
                </p>
                {note && <p className={styles.body}>{note}</p>}
                <div className={styles.actions}>
                    {state === 'gecti' ? (
                        <Button to={chapterTo}>{t('result.back')}</Button>
                    ) : (
                        <Button onClick={onRetry} leadingIcon={<RetryIcon size={18} />}>
                            {t('result.newQuiz')}
                        </Button>
                    )}
                    <Button variant="sessiz" onClick={onSkip}>
                        {t('app.skip')}
                    </Button>
                </div>
            </div>
        </section>
    );
}
