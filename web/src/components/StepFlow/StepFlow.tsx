import { cx } from '../../lib/cx';
import styles from './StepFlow.module.css';

export interface Step {
    title: string;
    note: string;
    accent?: boolean;
}

export function StepFlow({ steps, label }: { steps: Step[]; label: string }) {
    return (
        <ol className={styles.flow} aria-label={label}>
            {steps.map((step, i) => (
                <li key={step.title} className={cx(styles.step, step.accent && styles.accent)}>
                    <span className={styles.number} aria-hidden="true">
                        {String(i + 1).padStart(2, '0')}
                    </span>
                    <span className={styles.title}>{step.title}</span>
                    <span className={styles.note}>{step.note}</span>
                </li>
            ))}
        </ol>
    );
}
