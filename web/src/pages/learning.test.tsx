import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import tr from '../locales/tr.json';
import { detail, renderApp, stubApi, summary } from '../test/app';

afterEach(() => {
    vi.unstubAllGlobals();
    sessionStorage.clear();
});

const chapters = () => Response.json([summary(1), summary(2), summary(3)]);
const chapterRoutes = (chapter = detail()) => ({
    '/api/chapters': chapters,
    '/api/chapters/bolum-1': () => Response.json(chapter),
});

const quiz = {
    id: 'q1',
    chapterId: 'bolum-1',
    rules: { questionCount: 5, passScore: 3, pointsPerCorrectAnswer: 10 },
    questions: [1, 2].map((n) => ({
        id: `s${n}`,
        question: `Soru metni ${n}`,
        options: ['A şıkkı', 'B şıkkı'],
    })),
};

const answer = (isCorrect: boolean, attempt: object | null = null) =>
    Response.json({
        isCorrect,
        correctIndex: 0,
        explanation: 'Açıklama.',
        sourceQuote: 'A quote.',
        attempt,
        pointsEarned: isCorrect ? 10 : 0,
    });

const attempt = (passed: boolean) => ({
    score: passed ? 4 : 1,
    questionCount: 5,
    pointsEarned: passed ? 40 : 10,
    passed,
});

function quizRoutes(passed: boolean) {
    let asked = 0;
    return {
        ...chapterRoutes(),
        'POST /api/quizzes': () => Response.json(quiz),
        'POST /api/quizzes/q1/answers': () =>
            ++asked === 1 ? answer(true) : answer(false, attempt(passed)),
    };
}

const option = (name: string) => screen.getByRole('radio', { name });

async function solveQuiz() {
    await userEvent.click(await screen.findByRole('radio', { name: 'A şıkkı' }));
    await userEvent.click(await screen.findByRole('button', { name: tr.quiz.next }));
    await userEvent.click(screen.getByRole('radio', { name: 'B şıkkı' }));
    await userEvent.click(await screen.findByRole('button', { name: tr.quiz.seeResult }));
}

describe('Quiz', () => {
    it('bir kez üretir, seçimi kilitler, açıklama ve kutlama gösterir', async () => {
        const api = stubApi(quizRoutes(true));
        renderApp('/bolumler/bolum-1/quiz');

        await userEvent.click(await screen.findByRole('radio', { name: 'B şıkkı' }));

        expect(await screen.findByText('A quote.')).toBeInTheDocument();
        expect(option('A şıkkı')).toBeDisabled();
        expect(option('B şıkkı')).toBeDisabled();
        expect(option('A şıkkı')).toHaveAttribute('data-state', 'dogru');
        expect(option('B şıkkı')).toHaveAttribute('data-state', 'yanlis');
        expect(option('B şıkkı')).toHaveAttribute('aria-checked', 'true');
        expect(api.calls('/api/quizzes')).toHaveLength(1);
        expect(api.calls('/api/quizzes/q1/answers')).toHaveLength(1);

        // İlk cevap doğruydu (sahte sunucu): kutlama "Geç" ile kapanır.
        await userEvent.click(screen.getByRole('button', { name: tr.app.skip }));
        expect(screen.queryByText('DOĞRU! +10')).not.toBeInTheDocument();
    });

    it.each([
        [true, tr.result.title.gecti, '4 / 5 doğru · +40 puan'],
        [false, tr.result.title.kaldi, '1 / 5 doğru · +10 puan'],
    ])('sonuç ekranı (geçti: %s)', async (passed, title, score) => {
        stubApi(quizRoutes(passed));
        renderApp('/bolumler/bolum-1/quiz');

        await solveQuiz();

        expect(screen.getByRole('heading', { name: title })).toBeInTheDocument();
        expect(screen.getByText(score)).toBeInTheDocument();
    });

    it('yenilenen sayfa devam edilemediğini söyler ve yeni quiz başlatır', async () => {
        sessionStorage.setItem('orbitnet.quiz.bolum-1', 'eski');
        const api = stubApi(quizRoutes(true));
        renderApp('/bolumler/bolum-1/quiz');

        expect(
            await screen.findByRole('heading', { name: tr.result.title.kesildi }),
        ).toBeInTheDocument();
        expect(api.calls('/api/quizzes')).toHaveLength(0);

        await userEvent.click(screen.getByRole('button', { name: tr.result.newQuiz }));
        expect(await screen.findByText('Soru metni 1')).toBeInTheDocument();
    });

    it('bölümü tamamlayan cevaptan sonra kapanış sahnesi çıkar', async () => {
        let done = false;
        const routes = quizRoutes(true);
        stubApi({
            ...routes,
            '/api/chapters/bolum-1': () =>
                Response.json(
                    detail({
                        progress: done
                            ? {
                                  status: 'completed',
                                  bestScore: 4,
                                  quizPassed: true,
                                  completedAt: '2026-12-14T00:00:00Z',
                              }
                            : null,
                        completionPoints: done ? 50 : null,
                    }),
                ),
            'POST /api/quizzes/q1/answers': (body) => {
                done = (body as { questionId: string }).questionId === 's2';
                return done ? answer(false, attempt(true)) : answer(true);
            },
        });
        renderApp('/bolumler/bolum-1/quiz');

        await userEvent.click(await screen.findByRole('radio', { name: 'A şıkkı' }));
        await userEvent.click(await screen.findByRole('button', { name: tr.quiz.next }));
        await userEvent.click(screen.getByRole('radio', { name: 'B şıkkı' }));

        expect(await screen.findByText('Kapanış metni.')).toBeInTheDocument();
        expect(screen.getByText('+50 puan')).toBeInTheDocument();
        await userEvent.click(screen.getByRole('button', { name: tr.app.skip }));
        await userEvent.click(screen.getByRole('button', { name: tr.quiz.seeResult }));
        expect(screen.getByRole('heading', { name: tr.result.title.gecti })).toBeInTheDocument();
    });
});

describe('Bölüm', () => {
    it('alıştırmayı yanlış, iki ipucu ve çözümden geçirir', async () => {
        const hints = ['Birinci.', 'İkinci.'];
        const api = stubApi({
            ...chapterRoutes(),
            'POST /api/chapters/bolum-1/tasks/gorev-1/check': () =>
                Response.json({ correct: false }),
            'POST /api/chapters/bolum-1/tasks/gorev-1/hints': (body) => {
                const { index } = body as { index: number };
                return Response.json(
                    index < 2
                        ? { text: hints[index], isSolution: false, answer: null }
                        : { text: 'Çözüm açıklaması.', isSolution: true, answer: 'using' },
                );
            },
        });
        renderApp('/bolumler/bolum-1');
        const click = async (name: string) =>
            userEvent.click(await screen.findByRole('button', { name }));

        await userEvent.click(await screen.findByRole('tab', { name: tr.chapter.step.uygula }));
        const blank = screen.getByLabelText(tr.exercise.blank);
        await userEvent.type(blank, 'yanlış{Enter}');
        expect(await screen.findByText(tr.exercise.wrong)).toBeInTheDocument();
        expect(blank).toHaveAttribute('aria-invalid', 'true');

        await click(tr.exercise.retry);
        await click(tr.exercise.hint);
        expect(await screen.findByText('Birinci.')).toBeInTheDocument();
        await click(tr.exercise.nextHint);
        await click(tr.exercise.solution);

        expect(await screen.findByText(tr.exercise.solved)).toBeInTheDocument();
        expect(blank).toHaveValue('using');
        expect(blank).toHaveAttribute('readonly');
        expect(
            api
                .calls('/api/chapters/bolum-1/tasks/gorev-1/hints')
                .map(([, init]) => JSON.parse(init!.body as string).index),
        ).toEqual([0, 1, 2]);
    });

    it('ilk doğru cevapta +15 yazar ve görev kartını tamamlar', async () => {
        stubApi({
            ...chapterRoutes(),
            'POST /api/chapters/bolum-1/tasks/gorev-1/check': () =>
                Response.json({ correct: true, pointsEarned: 15 }),
        });
        renderApp('/bolumler/bolum-1');

        await userEvent.click(await screen.findByRole('tab', { name: tr.chapter.step.uygula }));
        await userEvent.type(screen.getByLabelText(tr.exercise.blank), 'using{Enter}');

        expect(await screen.findByText('Doğru. +15')).toBeInTheDocument();
        const card = screen.getByRole('button', { name: /Hedef 1/ });
        expect(within(card).getByText(tr.chapter.taskState.tamamlandi)).toBeInTheDocument();
    });

    it('girişsizde 2. bölüm kilitlidir', async () => {
        stubApi(
            {
                '/api/chapters': chapters,
                '/api/chapters/bolum-2': () =>
                    Response.json(detail({ ordinal: 2, slug: 'bolum-2' })),
            },
            { signedIn: false },
        );
        renderApp('/bolumler/bolum-2');

        expect(await screen.findByText(tr.chapters.lockedNote)).toBeInTheDocument();
        expect(screen.queryByRole('tab')).not.toBeInTheDocument();
    });

    it('başlangıç sorusu sohbette bir kez gönderilir', async () => {
        const api = stubApi({
            ...chapterRoutes(),
            '/api/conversations': () => Response.json([]),
            '/api/chat': () =>
                new Response(
                    'event: meta\ndata: {"conversationId":"c1","messageId":"m1"}\n\n' +
                        'event: delta\ndata: {"text":"Cevap metni."}\n\n' +
                        'event: done\ndata: {}\n\n',
                ),
        });
        renderApp('/bolumler/bolum-1');

        await userEvent.click(await screen.findByRole('tab', { name: tr.chapter.step.sor }));
        await userEvent.click(screen.getByRole('button', { name: 'Soru 1?' }));

        expect(await screen.findByText('Cevap metni.')).toBeInTheDocument();
        expect(api.calls('/api/chat')).toHaveLength(1);
        expect(JSON.parse(api.calls('/api/chat')[0]![1]!.body as string)).toMatchObject({
            message: 'Soru 1?',
            chapterId: 'bolum-1',
        });
        expect(screen.getByRole('button', { name: tr.chat.makeQuiz })).toBeInTheDocument();
        expect(screen.getByRole('link', { name: /Hedef 2/ })).toBeInTheDocument();
    });
});

describe('Netera sistemi ve günlük', () => {
    it('girişsizde diğer gezegenler kilitlidir', async () => {
        stubApi(chapterRoutes(), { signedIn: false });
        renderApp('/bolumler');

        const map = await screen.findByRole('list', { name: tr.chapters.planets });
        expect(within(map).getAllByText(tr.planetState.kilit)).toHaveLength(2);
        await userEvent.click(within(map).getByRole('button', { name: /Bölüm adı 2/ }));
        expect(screen.getByText(tr.chapters.lockedNote)).toBeInTheDocument();
    });

    it('günlük sayıları, rozetleri ve hareketleri gösterir', async () => {
        stubApi({
            ...chapterRoutes(),
            '/api/me/progress': () =>
                Response.json({
                    stats: {
                        totalPoints: 65,
                        streakDays: 2,
                        tasksCompleted: 3,
                        tasksTotal: 9,
                        quizAccuracy: 0.8,
                    },
                    badges: [
                        { kind: 'ilk-inis', earned: true },
                        { kind: 'tam-quiz', earned: false },
                    ],
                    recentActivity: [
                        {
                            type: 'task_completed',
                            chapterSlug: 'bolum-1',
                            points: 15,
                            createdAt: new Date().toISOString(),
                        },
                    ],
                }),
        });
        renderApp('/gunluk');

        for (const text of ['65', '2 gün', '3 / 9', '%80', tr.journal.badge['tam-quiz']]) {
            expect(await screen.findByText(text)).toBeInTheDocument();
        }
        expect(screen.getByText('Bölüm 1 · alıştırma çözüldü · +15')).toBeInTheDocument();
        expect(screen.getByText(tr.journal.notEarned)).toBeInTheDocument();
    });
});
