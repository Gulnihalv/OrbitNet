import { useId, type FormEvent, type KeyboardEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { ArrowIcon } from '../Icon/icons';
import styles from './Composer.module.css';

interface ComposerProps {
    value: string;
    onChange: (value: string) => void;
    onSubmit: () => void;
    /** Gönderme kapalı; yazmaya devam edilebilir. */
    disabled?: boolean;
    maxLength?: number;
    /** Sohbet dışında kullanılırken. */
    placeholder?: string;
    note?: string;
}

export function Composer({
    value,
    onChange,
    onSubmit,
    disabled,
    maxLength,
    placeholder,
    note,
}: ComposerProps) {
    const { t } = useTranslation();
    const id = useId();
    const canSend = !disabled && value.trim().length > 0;

    function submit(event?: FormEvent) {
        event?.preventDefault();
        if (canSend) onSubmit();
    }

    function onKeyDown(event: KeyboardEvent<HTMLTextAreaElement>) {
        if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) {
            event.preventDefault();
            submit();
        }
    }

    return (
        <div className={styles.composer}>
            <form className={styles.box} onSubmit={submit}>
                <label className="sr-only" htmlFor={id}>
                    {t('chat.inputLabel')}
                </label>
                <textarea
                    id={id}
                    className={styles.input}
                    rows={2}
                    value={value}
                    maxLength={maxLength}
                    placeholder={placeholder ?? t('chat.placeholder')}
                    onChange={(event) => onChange(event.target.value)}
                    onKeyDown={onKeyDown}
                />
                <button
                    type="submit"
                    className={styles.send}
                    aria-label={t('chat.send')}
                    disabled={!canSend}
                >
                    <ArrowIcon size={20} />
                </button>
            </form>
            <p className={styles.note}>{note ?? t('chat.note')}</p>
        </div>
    );
}
