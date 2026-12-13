import { useEffect, useRef, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { CloseIcon } from '../../components/Icon/icons';
import styles from './ChatPage.module.css';

/** Dar ekranda geçmiş ve kaynaklar. Yerel <dialog>: odak hapsi ve Escape tarayıcıdan gelir. */
interface DrawerProps {
    onClose: () => void;
    /** Açılınca odaklanacak öğe (tıklanan atfın kaynak kartı). */
    focusId?: string;
    children: ReactNode;
}

export function Drawer({ onClose, focusId, children }: DrawerProps) {
    const { t } = useTranslation();
    const ref = useRef<HTMLDialogElement>(null);

    useEffect(() => {
        const dialog = ref.current;
        if (dialog && !dialog.open) dialog.showModal?.();
        return () => dialog?.close?.();
    }, []);

    // showModal'dan sonra çalışmalı; yoksa dialog odağı ilk düğmeye geri alır.
    useEffect(() => {
        if (focusId) document.getElementById(focusId)?.focus();
    }, [focusId]);

    return (
        <dialog
            ref={ref}
            className={styles.drawer}
            aria-label={t('chat.panels')}
            onCancel={onClose}
        >
            <button
                type="button"
                className={styles.close}
                aria-label={t('chat.close')}
                onClick={onClose}
            >
                <CloseIcon />
            </button>
            {children}
        </dialog>
    );
}
