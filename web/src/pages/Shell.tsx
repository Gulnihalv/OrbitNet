import { useQueryClient } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { useNavigate } from 'react-router';
import { signOut, useChapters, useLimits, useMe } from '../api/client';
import { BottomNav } from '../components/TopBar/BottomNav';
import { TopBar } from '../components/TopBar/TopBar';
import { usePhone } from '../lib/useMediaQuery';
import styles from './pages.module.css';

interface ShellProps {
    children: ReactNode;
    onMenu?: () => void;
    menuOpen?: boolean;
}

/** Ortak iskelet: üst menü, gövde, telefonda alt gezinme. */
export function Shell({ children, onMenu, menuOpen }: ShellProps) {
    const phone = usePhone();
    const me = useMe();
    const chapters = useChapters();
    const limits = useLimits();
    const queryClient = useQueryClient();
    const navigate = useNavigate();
    const level = me.data?.communicationLevel;
    const progress = level
        ? { done: level.current, total: level.max }
        : chapters.data && { done: 0, total: chapters.data.length };

    async function logout() {
        try {
            await signOut();
        } catch {
            return;
        }
        // Girişli veriler düşer; girişsiz görünüm yeniden okunur.
        queryClient.setQueryData(['me'], null);
        queryClient.removeQueries({ queryKey: ['progress'] });
        queryClient.removeQueries({ queryKey: ['conversations'] });
        void queryClient.invalidateQueries();
        void navigate('/');
    }

    return (
        <>
            <TopBar
                compact={phone}
                signedIn={!!me.data}
                initial={me.data?.login.charAt(0).toLocaleUpperCase('tr')}
                avatarUrl={me.data?.avatarUrl}
                onLogout={me.data ? () => void logout() : undefined}
                remaining={limits.data?.questions.remaining}
                progress={progress}
                onMenu={onMenu}
                menuOpen={menuOpen}
            />
            <main className={phone ? styles.withBottomNav : undefined}>{children}</main>
            {phone && <BottomNav />}
        </>
    );
}
