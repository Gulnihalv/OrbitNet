import { useTranslation } from 'react-i18next';
import art from '../../assets/linq-kutlama.svg';
import { Button } from '../Button/Button';
import styles from './Toast.module.css';

interface ToastProps {
    title: string;
    note?: string;
    onDismiss: () => void;
}

/** Kısa kutlama. Odağı çalmaz; "Geç" her zaman vardır. */
export function Toast({ title, note, onDismiss }: ToastProps) {
    const { t } = useTranslation();

    return (
        <div className={styles.toast} role="status">
            <img src={art} width={120} height={96} alt="" />
            <span className={styles.title}>{title}</span>
            {note && <span className={styles.note}>{note}</span>}
            <Button variant="sessiz" onClick={onDismiss}>
                {t('app.skip')}
            </Button>
        </div>
    );
}
