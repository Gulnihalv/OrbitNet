import { useId, useRef, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { cx } from '../../lib/cx';
import { exerciseView, type ExerciseState } from '../../lib/exercise';
import { Button } from '../Button/Button';
import { BulbIcon, CheckIcon, CloseIcon, RetryIcon } from '../Icon/icons';
import styles from './Exercise.module.css';

interface ExerciseProps {
    title: string;
    before: string;
    after: string;
    hintCount: number;
    state: ExerciseState;
    /** İstek sürerken düğmeler kapalıdır. */
    busy?: boolean;
    onChange: (value: string) => void;
    onCheck: () => void;
    onRetry: () => void;
    /** Sıradaki ipucunu; ipuçları bittiyse çözümü ister. */
    onHint: () => void;
}

/** Kod bloğunda tek bir boşluk. Doğruluğu bileşen bilmez. */
export function Exercise({
    title,
    before,
    after,
    hintCount,
    state,
    busy,
    onChange,
    onCheck,
    onRetry,
    onHint,
}: ExerciseProps) {
    const { t } = useTranslation();
    const id = useId();
    const input = useRef<HTMLInputElement>(null);
    const { phase, hints, value } = state;
    const open = phase === 'bos' || phase === 'yanlis';
    const hintLabel =
        hints.length >= hintCount
            ? t('exercise.solution')
            : hints.length === 0
              ? t('exercise.hint')
              : t(hints.length === 1 ? 'exercise.nextHint' : 'exercise.moreHint');

    function submit(event: FormEvent) {
        event.preventDefault();
        if (phase === 'bos' && !busy && value.trim()) onCheck();
    }

    function retry() {
        onRetry();
        input.current?.focus();
    }

    return (
        <form className={styles.exercise} data-state={exerciseView(state)} onSubmit={submit}>
            <h3 className={styles.title}>{title}</h3>
            <label className="sr-only" htmlFor={id}>
                {t('exercise.blank')}
            </label>
            <pre className={styles.code}>
                {before}
                <input
                    ref={input}
                    id={id}
                    className={cx(
                        styles.blank,
                        phase === 'yanlis' && styles.wrong,
                        !open && styles.right,
                    )}
                    type="text"
                    spellCheck={false}
                    autoCapitalize="off"
                    autoComplete="off"
                    autoCorrect="off"
                    size={Math.max(14, value.length + 2)}
                    value={value}
                    placeholder="…"
                    readOnly={!open}
                    aria-invalid={phase === 'yanlis' || undefined}
                    onChange={(event) => onChange(event.target.value)}
                />
                {after}
            </pre>
            <div role="status">
                {phase === 'yanlis' && (
                    <p className={cx(styles.result, styles.resultWrong)}>
                        <CloseIcon size={18} />
                        {t('exercise.wrong')}
                    </p>
                )}
                {phase === 'dogru' && (
                    <p className={cx(styles.result, styles.resultRight)}>
                        <CheckIcon size={18} />
                        {state.award === undefined
                            ? t('exercise.correct')
                            : t('exercise.correctAward', { points: state.award })}
                    </p>
                )}
                {phase === 'cozum' && (
                    <p className={styles.result}>
                        <CheckIcon size={18} />
                        {t('exercise.solved')}
                    </p>
                )}
            </div>
            {hints.map((hint, i) => (
                <div key={i} className={styles.hint}>
                    <span className={styles.hintLabel}>
                        <BulbIcon size={16} />
                        {t('exercise.hintLabel', { n: i + 1 })}
                    </span>
                    <p>{hint}</p>
                </div>
            ))}
            {state.solution && (
                <div className={styles.hint}>
                    <span className={styles.hintLabel}>{t('exercise.solutionLabel')}</span>
                    <p>{state.solution}</p>
                </div>
            )}
            {open && (
                <div className={styles.actions}>
                    {phase === 'bos' ? (
                        <Button type="submit" disabled={busy || !value.trim()}>
                            {t('exercise.check')}
                        </Button>
                    ) : (
                        <Button onClick={retry} leadingIcon={<RetryIcon size={18} />}>
                            {t('exercise.retry')}
                        </Button>
                    )}
                    <Button
                        variant="sessiz"
                        onClick={onHint}
                        disabled={busy}
                        leadingIcon={<BulbIcon size={18} />}
                    >
                        {hintLabel}
                    </Button>
                </div>
            )}
        </form>
    );
}
