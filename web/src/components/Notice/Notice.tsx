import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { cx } from '../../lib/cx';
import { Button } from '../Button/Button';
import styles from './Notice.module.css';

interface NoticeProps {
    tone: 'sinyal' | 'hata' | 'limit' | 'bilgi';
    children: ReactNode;
    action?: { label: string; onClick?: () => void; to?: string };
    /** Sonradan beliren uyarılar ekran okuyucuya duyurulur. */
    live?: boolean;
}

export function Notice({ tone, children, action, live }: NoticeProps) {
    const { t } = useTranslation();

    return (
        <div className={cx(styles.notice, styles[tone])} role={live ? 'status' : 'note'}>
            <span className={styles.label}>{t(`notice.${tone}`)}</span>
            <p className={styles.text}>{children}</p>
            {action && (
                <div className={styles.actions}>
                    <Button variant="ikincil" to={action.to} onClick={action.onClick}>
                        {action.label}
                    </Button>
                </div>
            )}
        </div>
    );
}
