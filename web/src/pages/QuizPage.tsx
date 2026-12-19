import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate, useParams } from 'react-router';
import { answerQuiz, ApiError, createQuiz, useChapter, useMe, type Schemas } from '../api/client';
import { Button } from '../components/Button/Button';
import { ChapterMeter } from '../components/ChapterMeter/ChapterMeter';
import { Notice } from '../components/Notice/Notice';
import { QuizOption } from '../components/QuizOption/QuizOption';
import { QuizResult } from '../components/QuizResult/QuizResult';
import { SourceQuote } from '../components/SourceQuote/SourceQuote';
import { StarField } from '../components/StarField/StarField';
import { Toast } from '../components/Toast/Toast';
import { cx } from '../lib/cx';
import { CompletionScene } from './learning/CompletionScene';
import { useChapterCompletion } from './learning/useChapterCompletion';
import { Shell } from './Shell';
import shared from './pages.module.css';
import styles from './learning/learning.module.css';

/** Kutlama birkaç saniyeyi geçmez. */
const CHEER_MS = 2500;

/** Yarım kalan quiz'in izi: sayfa yenilenirse sorular ve cevaplar geri gelmez. */
const marker = (slug: string) => `orbitnet.quiz.${slug}`;

export function QuizPage() {
    const { slug = '' } = useParams();
    return <QuizView key={slug} slug={slug} />;
}

function QuizView({ slug }: { slug: string }) {
    const { t } = useTranslation();
    const navigate = useNavigate();
    const me = useMe();
    const queryClient = useQueryClient();
    const chapter = useChapter(slug);
    const completion = useChapterCompletion(slug);
    const [interrupted, setInterrupted] = useState(
        () => sessionStorage.getItem(marker(slug)) !== null,
    );
    const [run, setRun] = useState(0);

    // Sinyal bilerek kullanılmaz: iptal edilen bir POST yeniden gönderilirdi.
    const quiz = useQuery({
        queryKey: ['quiz', slug, run],
        enabled: !interrupted,
        staleTime: Infinity,
        gcTime: 0,
        retry: false,
        queryFn: async () => {
            try {
                const created = await createQuiz(slug);
                sessionStorage.setItem(marker(slug), created.id);
                return created;
            } finally {
                // Hak düştü (ya da iade edildi); üst çubuktaki sayı tazelenir.
                void queryClient.invalidateQueries({ queryKey: ['limits'] });
            }
        },
    });

    const chapterTo = `/bolumler/${slug}`;

    function restart() {
        sessionStorage.removeItem(marker(slug));
        setInterrupted(false);
        setRun((x) => x + 1);
    }

    function leave() {
        sessionStorage.removeItem(marker(slug));
        void navigate(chapterTo);
    }

    let body;
    if (chapter.isError) {
        body = (
            <Notice tone="bilgi" action={{ label: t('chapters.backToSystem'), to: '/bolumler' }}>
                {t('chapters.notFound')}
            </Notice>
        );
    } else if (!chapter.data) {
        body = <p className={styles.muted}>{t('app.loading')}</p>;
    } else if (interrupted) {
        body = (
            <QuizResult
                state="kesildi"
                palette={chapter.data.planet.palette}
                seed={chapter.data.planet.seed}
                total={chapter.data.quiz.questionCount}
                pass={chapter.data.quiz.passScore}
                chapterTo={chapterTo}
                onRetry={restart}
                onSkip={leave}
            />
        );
    } else if (quiz.isError) {
        const status = quiz.error instanceof ApiError ? quiz.error.status : undefined;
        body =
            status === 401 ? (
                <Notice tone="bilgi" action={{ label: t('nav.login'), to: '/giris' }}>
                    {t('chapters.lockedNote')}
                </Notice>
            ) : status === 429 ? (
                <Notice
                    tone="limit"
                    live
                    action={{ label: t('quiz.backToChapter'), to: chapterTo }}
                >
                    {t(me.data ? 'quiz.limitSignedIn' : 'quiz.limit')}
                </Notice>
            ) : (
                <Notice tone="hata" live action={{ label: t('quiz.retry'), onClick: restart }}>
                    {t('quiz.failed')}
                </Notice>
            );
    } else if (!quiz.data) {
        body = (
            <p className={styles.muted} role="status">
                {t('quiz.preparing')}
            </p>
        );
    } else {
        // Kapanış sahnesi açıkken quiz sökülmez; "Geç" sonrası kaldığı yerden sürer.
        body = (
            <>
                {completion.completed && (
                    <CompletionScene chapter={chapter.data} onSkip={completion.dismiss} />
                )}
                <div className={styles.run} hidden={completion.completed}>
                    <QuizRun
                        key={quiz.data.id}
                        quiz={quiz.data}
                        chapter={chapter.data}
                        signedIn={!!me.data}
                        onFinished={() => {
                            sessionStorage.removeItem(marker(slug));
                            if (me.data) void completion.refresh();
                        }}
                        onLost={() => setInterrupted(true)}
                        onRetry={restart}
                        onSkip={leave}
                    />
                </div>
            </>
        );
    }

    return (
        <Shell>
            <div className={cx(shared.page, styles.layer)}>
                <StarField />
                <div className={styles.quiz}>{body}</div>
            </div>
        </Shell>
    );
}

interface QuizRunProps {
    quiz: Schemas['QuizResponse'];
    chapter: Schemas['ChapterDetail'];
    signedIn: boolean;
    /** Son cevap kaydedildi. */
    onFinished: () => void;
    /** Sunucu bu quiz'e artık cevap kabul etmiyor. */
    onLost: () => void;
    onRetry: () => void;
    onSkip: () => void;
}

function QuizRun({ quiz, chapter, signedIn, onFinished, onLost, onRetry, onSkip }: QuizRunProps) {
    const { t } = useTranslation();
    const [index, setIndex] = useState(0);
    const [picked, setPicked] = useState<number>();
    const [answer, setAnswer] = useState<Schemas['QuizAnswerResponse']>();
    const [points, setPoints] = useState(0);
    const [summary, setSummary] = useState<Schemas['QuizAttemptSummary']>();
    const [showResult, setShowResult] = useState(false);
    const [cheering, setCheering] = useState(false);
    const [failed, setFailed] = useState(false);

    const total = quiz.questions.length;
    const question = quiz.questions[index]!;

    useEffect(() => {
        if (!cheering) return;
        const timer = setTimeout(() => setCheering(false), CHEER_MS);
        return () => clearTimeout(timer);
    }, [cheering]);

    async function pick(option: number) {
        if (picked !== undefined) return;
        setPicked(option);
        setFailed(false);
        try {
            const response = await answerQuiz(quiz.id, {
                questionId: question.id,
                selectedIndex: option,
            });
            setAnswer(response);
            if (response.isCorrect) {
                setPoints((x) => x + response.pointsEarned);
                setCheering(true);
            }
            if (response.attempt) {
                setSummary(response.attempt);
                onFinished();
            }
        } catch (error) {
            if (error instanceof ApiError && (error.status === 404 || error.status === 409)) {
                onLost();
                return;
            }
            setPicked(undefined);
            setFailed(true);
        }
    }

    function next() {
        setCheering(false);
        if (summary) {
            setShowResult(true);
            return;
        }
        setIndex(index + 1);
        setPicked(undefined);
        setAnswer(undefined);
    }

    if (showResult && summary) {
        return (
            <QuizResult
                state={summary.passed ? 'gecti' : 'kaldi'}
                palette={chapter.planet.palette}
                seed={chapter.planet.seed}
                score={summary.score}
                total={summary.questionCount}
                pass={quiz.rules.passScore}
                points={summary.pointsEarned}
                note={signedIn ? undefined : t('quiz.loginToSave')}
                chapterTo={`/bolumler/${chapter.slug}`}
                onRetry={onRetry}
                onSkip={onSkip}
            />
        );
    }

    const answered = index + (answer ? 1 : 0);
    const optionState = (i: number) => {
        if (!answer) return 'bos';
        if (i === answer.correctIndex) return 'dogru';
        return i === picked ? 'yanlis' : 'bos';
    };

    return (
        <>
            <div className={styles.quizTop}>
                <span className={shared.eyebrow}>
                    {t('quiz.eyebrow', {
                        number: chapter.ordinal,
                        current: index + 1,
                        total,
                    })}
                </span>
                {signedIn && <span className={styles.points}>{t('quiz.points', { points })}</span>}
            </div>
            <ChapterMeter
                bare
                done={answered}
                total={total}
                current={answer ? undefined : index}
                ariaLabel={t('quiz.meter', { done: answered, total })}
            />
            <h1 className={styles.question}>{question.question}</h1>
            {cheering && (
                <div className={styles.cheer}>
                    <Toast
                        title={
                            signedIn
                                ? t('quiz.cheerPoints', { points: answer?.pointsEarned ?? 0 })
                                : t('quiz.cheer')
                        }
                        note={
                            summary
                                ? t('quiz.lastOne')
                                : t('quiz.remaining', { count: total - answered })
                        }
                        onDismiss={() => setCheering(false)}
                    />
                </div>
            )}
            <div className={styles.options} role="radiogroup" aria-label={t('quiz.options')}>
                {question.options.map((text, i) => (
                    <QuizOption
                        key={i}
                        state={optionState(i)}
                        checked={picked === i}
                        locked={picked !== undefined}
                        onClick={() => void pick(i)}
                    >
                        {text}
                    </QuizOption>
                ))}
            </div>
            {failed && (
                <Notice tone="hata" live>
                    {t('quiz.answerFailed')}
                </Notice>
            )}
            {answer && (
                <>
                    <p className={styles.explanation} role="status">
                        {answer.explanation}
                    </p>
                    <SourceQuote path={t('quiz.quoteSource')}>{answer.sourceQuote}</SourceQuote>
                    <div className={styles.quizBottom}>
                        <Button onClick={next} trailingIcon>
                            {t(summary ? 'quiz.seeResult' : 'quiz.next')}
                        </Button>
                    </div>
                </>
            )}
        </>
    );
}
