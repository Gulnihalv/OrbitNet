import type { ReactNode } from 'react';
import styles from './SourceQuote.module.css';

/** Dokümandan birebir alıntı; İngilizce orijinalinden, çevrilmez. */
export function SourceQuote({ path, children }: { path: string; children: ReactNode }) {
    return (
        <figure className={styles.quote}>
            <figcaption className={styles.path}>{path}</figcaption>
            <blockquote className={styles.text} lang="en">
                {children}
            </blockquote>
        </figure>
    );
}
