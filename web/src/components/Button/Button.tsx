import type { ReactNode } from 'react';
import { Link } from 'react-router';
import { cx } from '../../lib/cx';
import { ArrowIcon } from '../Icon/icons';
import styles from './Button.module.css';

interface ButtonProps {
    children: ReactNode;
    variant?: 'birincil' | 'ikincil' | 'sessiz';
    /** Verilirse bağlantı, verilmezse düğme üretilir. */
    to?: string;
    onClick?: () => void;
    type?: 'button' | 'submit';
    disabled?: boolean;
    trailingIcon?: boolean;
    leadingIcon?: ReactNode;
    pressed?: boolean;
    className?: string;
}

export function Button({
    children,
    variant = 'birincil',
    to,
    onClick,
    type = 'button',
    disabled,
    trailingIcon,
    leadingIcon,
    pressed,
    className,
}: ButtonProps) {
    const classes = cx(styles.button, styles[variant], className);
    const content = (
        <>
            {leadingIcon}
            {children}
            {trailingIcon && <ArrowIcon size={20} />}
        </>
    );

    return to ? (
        <Link className={classes} to={to} onClick={onClick}>
            {content}
        </Link>
    ) : (
        <button
            className={classes}
            type={type}
            onClick={onClick}
            disabled={disabled}
            aria-pressed={pressed}
        >
            {content}
        </button>
    );
}
