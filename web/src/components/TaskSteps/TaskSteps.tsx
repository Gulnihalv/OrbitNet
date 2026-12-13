import type { KeyboardEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { cx } from '../../lib/cx';
import { CheckIcon } from '../Icon/icons';
import styles from './TaskSteps.module.css';

export const STEPS = ['oku', 'sor', 'uygula'] as const;
export type Step = (typeof STEPS)[number];

interface TaskStepsProps {
    /** Sekme ve panel kimlikleri bundan üretilir: `<idPrefix>-tab-<adım>`, `<idPrefix>-panel`. */
    idPrefix: string;
    active: Step;
    done?: Step[];
    onPick: (step: Step) => void;
}

export function TaskSteps({ idPrefix, active, done = [], onPick }: TaskStepsProps) {
    const { t } = useTranslation();

    function onKeyDown(event: KeyboardEvent<HTMLDivElement>) {
        const move = event.key === 'ArrowRight' ? 1 : event.key === 'ArrowLeft' ? -1 : 0;
        if (!move) return;
        event.preventDefault();
        const next = STEPS[(STEPS.indexOf(active) + move + STEPS.length) % STEPS.length]!;
        onPick(next);
        document.getElementById(`${idPrefix}-tab-${next}`)?.focus();
    }

    return (
        <div
            className={styles.tabs}
            role="tablist"
            aria-label={t('chapter.steps')}
            onKeyDown={onKeyDown}
        >
            {STEPS.map((step) => (
                <button
                    key={step}
                    id={`${idPrefix}-tab-${step}`}
                    type="button"
                    role="tab"
                    aria-selected={step === active}
                    aria-controls={`${idPrefix}-panel`}
                    tabIndex={step === active ? 0 : -1}
                    className={cx(styles.tab, step === active && styles.active)}
                    onClick={() => onPick(step)}
                >
                    {t(`chapter.step.${step}`)}
                    {done.includes(step) && (
                        <span className={styles.check}>
                            <CheckIcon size={16} />
                            <span className="sr-only">{t('chapter.stepDone')}</span>
                        </span>
                    )}
                </button>
            ))}
        </div>
    );
}
