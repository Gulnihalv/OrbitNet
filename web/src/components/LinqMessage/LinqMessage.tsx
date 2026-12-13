import type { ReactNode } from 'react';
import avatar from '../../assets/linq-avatar.svg';
import { Button } from '../Button/Button';
import styles from './LinqMessage.module.css';

export interface MessageAction {
    label: string;
    onClick: () => void;
    pressed?: boolean;
    disabled?: boolean;
}

interface LinqMessageProps {
    /** Linq'in tek satırı. LLM'den gelmez. */
    voice?: string;
    /** Son paragrafın sonunda imleç yanar. */
    streaming?: boolean;
    actions?: MessageAction[];
    children: ReactNode;
}

export function LinqMessage({ voice, streaming, actions, children }: LinqMessageProps) {
    return (
        <div className={styles.message}>
            <img className={styles.avatar} src={avatar} width={44} height={44} alt="Linq" />
            <div className={styles.body}>
                {voice && <p className={styles.voice}>{voice}</p>}
                <div
                    className={styles.card}
                    data-streaming={streaming || undefined}
                    aria-busy={streaming}
                >
                    {children}
                </div>
                {actions && actions.length > 0 && (
                    <div className={styles.actions}>
                        {actions.map((action) => (
                            <Button
                                key={action.label}
                                variant="sessiz"
                                onClick={action.onClick}
                                pressed={action.pressed}
                                disabled={action.disabled}
                            >
                                {action.label}
                            </Button>
                        ))}
                    </div>
                )}
            </div>
        </div>
    );
}
