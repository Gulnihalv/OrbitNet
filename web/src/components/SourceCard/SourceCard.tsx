import styles from './SourceCard.module.css';

interface SourceCardProps {
    n: number;
    id: string;
    title: string;
    path: string;
    quote?: string;
    href: string;
}

export function SourceCard({ n, id, title, path, quote, href }: SourceCardProps) {
    return (
        <a className={styles.card} id={id} href={href} target="_blank" rel="noreferrer">
            <span className={styles.top}>
                <span className={styles.number} aria-hidden="true">
                    {n}
                </span>
                <span className={styles.title}>{title}</span>
            </span>
            <span className={styles.path}>{path}</span>
            {quote && (
                <span className={styles.quote} lang="en">
                    {quote}
                </span>
            )}
        </a>
    );
}
