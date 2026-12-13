import type { ReactNode } from 'react';
import styles from './UserBubble.module.css';

export function UserBubble({ children }: { children: ReactNode }) {
    return <div className={styles.bubble}>{children}</div>;
}
