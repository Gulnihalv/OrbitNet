import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import tr from '../locales/tr.json';
import { renderApp, stubApi } from '../test/app';

describe('Giriş', () => {
    it('GitHub düğmesi çalışır ve girişten sonra dönülecek yolu taşır', async () => {
        stubApi({ '/api/chapters': () => Response.json([]) }, { signedIn: false });
        renderApp('/giris');

        const link = await screen.findByRole('link', { name: tr.login.button });

        expect(link).toHaveAttribute('href', '/auth/login?returnUrl=%2Fsohbet');
        expect(screen.queryByText('Yakında')).not.toBeInTheDocument();
    });

    it('dönülecek yol adresten gelir', async () => {
        stubApi({ '/api/chapters': () => Response.json([]) }, { signedIn: false });
        renderApp('/giris?returnUrl=/bolumler');

        const link = await screen.findByRole('link', { name: tr.login.button });

        expect(link).toHaveAttribute('href', '/auth/login?returnUrl=%2Fbolumler');
    });
});

describe('Üst çubuk', () => {
    it('kalan soru hakkını girişsizde de gösterir', async () => {
        stubApi({ '/api/chapters': () => Response.json([]) }, { signedIn: false });
        renderApp('/giris');

        expect(await screen.findByText('24 soru hakkın var')).toBeInTheDocument();
    });

    it('girişliyken profil ve çıkış vardır; çıkış oturumu kapatır', async () => {
        let signedOut = false;
        const api = stubApi({
            '/api/chapters': () => Response.json([]),
            '/api/me': () =>
                signedOut
                    ? new Response(null, { status: 401 })
                    : Response.json({
                          login: 'astronot',
                          avatarUrl: null,
                          communicationLevel: { current: 0, max: 3 },
                          limits: {
                              questions: { limit: 30, remaining: 24 },
                              quizzes: { limit: 5, remaining: 5 },
                              resetsAt: '2030-01-10T21:00:00Z',
                          },
                      }),
            'POST /auth/logout': () => {
                signedOut = true;
                return new Response(null, { status: 204 });
            },
        });
        renderApp('/giris');

        const header = await screen.findByRole('banner');
        expect(
            await within(header).findByRole('link', { name: tr.nav.profile }),
        ).toBeInTheDocument();
        await userEvent.click(within(header).getByRole('button', { name: tr.nav.logout }));

        await waitFor(() =>
            expect(screen.getByRole('link', { name: tr.nav.login })).toBeInTheDocument(),
        );
        expect(
            api.fetch.mock.calls.some(([p, i]) => p === '/auth/logout' && i?.method === 'POST'),
        ).toBe(true);
    });
});
