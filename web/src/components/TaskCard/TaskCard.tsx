import { useTranslation } from 'react-i18next';
import { cx } from '../../lib/cx';
import { CheckIcon } from '../Icon/icons';
import styles from './TaskCard.module.css';

export type TaskState = 'baslamadi' | 'devam' | 'tamamlandi';

interface TaskCardProps {
    number: number;
    goal: string;
    state: TaskState;
    selected: boolean;
    onClick: () => void;
}

export function TaskCard({ number, goal, state, selected, onClick }: TaskCardProps) {
    const { t } = useTranslation();

    return (
        <button
            type="button"
            className={cx(styles.card, styles[state], selected && styles.selected)}
            aria-pressed={selected}
            onClick={onClick}
        >
            <span className={styles.top}>
                <span className={styles.number}>{t('chapter.taskNumber', { number })}</span>
                {state === 'tamamlandi' && (
                    <span className={styles.check}>
                        <CheckIcon size={18} />
                    </span>
                )}
            </span>
            <span className={styles.goal}>{goal}</span>
            <span className={styles.state}>{t(`chapter.taskState.${state}`)}</span>
        </button>
    );
}
