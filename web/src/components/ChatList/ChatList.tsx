import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';
import { cx } from '../../lib/cx';
import { Button } from '../Button/Button';
import styles from './ChatList.module.css';

export interface ChatListItem {
    id: string;
    title: string;
    time: string;
    to: string;
    active: boolean;
}

interface ChatListProps {
    items: ChatListItem[];
    newChatTo: string;
    onSelect?: () => void;
}

export function ChatList({ items, newChatTo, onSelect }: ChatListProps) {
    const { t } = useTranslation();

    return (
        <nav className={styles.history} aria-label={t('chat.historyLabel')}>
            <h2 className={styles.heading}>{t('chat.historyTitle')}</h2>
            <ul className={styles.list}>
                {items.map((item) => (
                    <li key={item.id}>
                        <Link
                            className={cx(styles.row, item.active && styles.active)}
                            to={item.to}
                            aria-current={item.active ? 'page' : undefined}
                            onClick={onSelect}
                        >
                            <span className={styles.title}>{item.title}</span>
                            <span className={styles.time}>{item.time}</span>
                        </Link>
                    </li>
                ))}
            </ul>
            <Button variant="ikincil" to={newChatTo} onClick={onSelect} className={styles.new}>
                {t('chat.newChat')}
            </Button>
        </nav>
    );
}
