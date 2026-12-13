import { useState } from 'react';

/** `data-theme` değerleri. tokens.json'daki "gece" ve "aydinlik" karşılığıdır (gen-tokens.mjs). */
export type Theme = 'dark' | 'light';

const KEY = 'orbitnet.theme';

/** Kayıtlı seçim; yoksa işletim sisteminin tercihi, o da yoksa koyu. */
export function preferredTheme(): Theme {
    const stored = read();
    if (stored === 'dark' || stored === 'light') return stored;
    return window.matchMedia?.('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
}

export function applyTheme(theme: Theme) {
    document.documentElement.dataset.theme = theme;
}

export function useTheme() {
    const [theme, setTheme] = useState<Theme>(
        () => (document.documentElement.dataset.theme as Theme | undefined) ?? preferredTheme(),
    );

    function toggle() {
        const next = theme === 'dark' ? 'light' : 'dark';
        applyTheme(next);
        try {
            localStorage.setItem(KEY, next);
        } catch {
            // Depolama kapalıysa seçim yalnızca bu oturumda geçerlidir.
        }
        setTheme(next);
    }

    return { theme, toggle };
}

function read(): string | null {
    try {
        return localStorage.getItem(KEY);
    } catch {
        return null;
    }
}
