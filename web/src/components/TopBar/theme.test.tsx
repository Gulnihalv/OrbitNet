import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { preferredTheme } from '../../lib/theme';
import tr from '../../locales/tr.json';
import { renderApp, stubApi } from '../../test/app';

const prefersLight = (light: boolean) =>
    vi.stubGlobal('matchMedia', (query: string) => ({
        matches: light && query.includes('prefers-color-scheme: light'),
        addEventListener: () => {},
        removeEventListener: () => {},
    }));

beforeEach(() => {
    localStorage.clear();
    delete document.documentElement.dataset.theme;
});
afterEach(() => vi.unstubAllGlobals());

describe('tema', () => {
    it('seçim yoksa sistem tercihini, o da yoksa koyuyu kullanır', () => {
        prefersLight(false);
        expect(preferredTheme()).toBe('dark');
        prefersLight(true);
        expect(preferredTheme()).toBe('light');
    });

    it('kayıtlı seçim sistem tercihinden önce gelir', () => {
        prefersLight(true);
        localStorage.setItem('orbitnet.theme', 'dark');
        expect(preferredTheme()).toBe('dark');
    });

    it('düğme temayı değiştirir ve kaydeder', async () => {
        stubApi({ '/api/chapters': () => Response.json([]) });
        renderApp('/giris');

        await userEvent.click(screen.getByRole('button', { name: tr.nav.themeLight }));
        expect(document.documentElement.dataset.theme).toBe('light');
        expect(localStorage.getItem('orbitnet.theme')).toBe('light');

        await userEvent.click(screen.getByRole('button', { name: tr.nav.themeDark }));
        expect(document.documentElement.dataset.theme).toBe('dark');
    });
});
