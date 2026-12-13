import type { ReactNode } from 'react';
import { cx } from '../../lib/cx';
import { CheckIcon, CloseIcon } from '../Icon/icons';
import styles from './QuizOption.module.css';

interface QuizOptionProps {
    children: ReactNode;
    state?: 'bos' | 'dogru' | 'yanlis';
    /** Kullanıcının seçtiği şık. */
    checked: boolean;
    /** Seçim yapıldı: hiçbir şık artık değiştirilemez. */
    locked: boolean;
    onClick: () => void;
}

export function QuizOption({ children, state = 'bos', checked, locked, onClick }: QuizOptionProps) {
    return (
        <button
            type="button"
            role="radio"
            className={cx(styles.option, state !== 'bos' && styles[state])}
            aria-checked={checked}
            data-state={state}
            disabled={locked}
            onClick={onClick}
        >
            {state === 'dogru' && (
                <span className={styles.check}>
                    <CheckIcon />
                </span>
            )}
            {state === 'yanlis' && (
                <span className={styles.cross}>
                    <CloseIcon />
                </span>
            )}
            <span>{children}</span>
        </button>
    );
}
