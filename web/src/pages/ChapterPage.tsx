import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate, useParams, useSearchParams } from 'react-router';
import {
    checkTask,
    requestHint,
    useChapter,
    useChapters,
    useMe,
    type Schemas,
} from '../api/client';
import { Button } from '../components/Button/Button';
import { Composer } from '../components/Composer/Composer';
import { Exercise } from '../components/Exercise/Exercise';
import { Notice } from '../components/Notice/Notice';
import { Planet } from '../components/Planet/Planet';
import { StarField } from '../components/StarField/StarField';
import { StarterQuestions } from '../components/StarterQuestions/StarterQuestions';
import { TaskCard, type TaskState } from '../components/TaskCard/TaskCard';
import { TaskSteps, type Step } from '../components/TaskSteps/TaskSteps';
import { cx } from '../lib/cx';
import {
    emptyExercise,
    exerciseReducer,
    type ExerciseAction,
    type ExerciseState,
} from '../lib/exercise';
import { planetState } from '../lib/planetState';
import { QUIZ_PASS_SCORE, QUIZ_QUESTION_COUNT, TASK_POINTS } from '../lib/points';
import { taskState } from '../lib/taskState';
import { usePhone } from '../lib/useMediaQuery';
import { CompletionScene } from './learning/CompletionScene';
import { useChapterCompletion } from './learning/useChapterCompletion';
import { Shell } from './Shell';
import shared from './pages.module.css';
import styles from './learning/learning.module.css';

const BLANK = '{{_}}';
const MAX_QUESTION_LENGTH = 4000;

export function ChapterPage() {
    const { slug = '' } = useParams();
    // Bölüm değişince bütün sayfa durumu sıfırlanır.
    return <ChapterView key={slug} slug={slug} />;
}

function ChapterView({ slug }: { slug: string }) {
    const { t } = useTranslation();
    const [params] = useSearchParams();
    const phone = usePhone();
    const me = useMe();
    const chapters = useChapters();
    const chapter = useChapter(slug);
    const completion = useChapterCompletion(slug);
    const [picked, setPicked] = useState<string>();
    const [step, setStep] = useState<Step>('oku');
    const [exercises, setExercises] = useState<Record<string, ExerciseState>>({});

    const data = chapter.data;
    const summary = chapters.data?.find((c) => c.slug === slug);
    const signedIn = !!me.data;

    const stateOf = (task: Schemas['ChapterTaskResponse']): TaskState => {
        const phase = exercises[task.key]?.phase;
        return phase === 'dogru' || phase === 'cozum' ? 'tamamlandi' : taskState(task.progress);
    };

    // İlk seçim bir kez yapılır; görev tamamlanınca panel başka göreve atlamaz.
    if (data && picked === undefined) {
        const wanted =
            data.tasks.find((x) => x.key === params.get('task')) ??
            data.tasks.find((x) => taskState(x.progress) !== 'tamamlandi') ??
            data.tasks[0];
        if (wanted) setPicked(wanted.key);
    }
    const task = data?.tasks.find((x) => x.key === picked);

    const locked =
        !me.isPending && !signedIn && !!summary && planetState(summary, false) === 'kilit';
    const state = summary && planetState(summary, signedIn);

    let body;
    if (chapter.isError) {
        body = (
            <Notice tone="bilgi" action={{ label: t('chapters.backToSystem'), to: '/bolumler' }}>
                {t('chapters.notFound')}
            </Notice>
        );
    } else if (!data || !summary || !state || me.isPending) {
        body = <p className={styles.muted}>{t('app.loading')}</p>;
    } else if (completion.completed) {
        body = <CompletionScene chapter={data} onSkip={completion.dismiss} />;
    } else {
        const done = data.tasks.filter((x) => stateOf(x) === 'tamamlandi').length;
        body = (
            <>
                <header className={styles.chapterTop}>
                    <Planet
                        palette={data.planet.palette}
                        seed={data.planet.seed}
                        state={state}
                        size={phone ? 84 : 148}
                    />
                    <div className={styles.headerText}>
                        <span className={shared.eyebrow}>
                            {t('chapter.eyebrow', {
                                number: data.ordinal,
                                done,
                                total: data.tasks.length,
                            })}
                        </span>
                        <h1 className={shared.h1}>{data.title}</h1>
                        {!phone && <p className={shared.narrative}>{data.introText}</p>}
                    </div>
                </header>
                {phone && <p className={shared.narrative}>{data.introText}</p>}
                {locked ? (
                    <Notice tone="bilgi" action={{ label: t('nav.login'), to: '/giris' }}>
                        {t('chapters.lockedNote')}
                    </Notice>
                ) : (
                    <>
                        <ul className={styles.tasks} aria-label={t('chapter.tasks')}>
                            {data.tasks.map((x, i) => (
                                <li key={x.key}>
                                    <TaskCard
                                        number={i + 1}
                                        goal={x.goal}
                                        state={stateOf(x)}
                                        selected={x.key === picked}
                                        onClick={() => {
                                            setPicked(x.key);
                                            setStep('oku');
                                        }}
                                    />
                                </li>
                            ))}
                        </ul>
                        {task && (
                            <TaskPanel
                                key={task.key}
                                slug={slug}
                                task={task}
                                step={step}
                                onStep={setStep}
                                signedIn={signedIn}
                                completed={stateOf(task) === 'tamamlandi'}
                                exercise={exercises[task.key] ?? emptyExercise}
                                dispatch={(action) =>
                                    setExercises((all) => ({
                                        ...all,
                                        [task.key]: exerciseReducer(
                                            all[task.key] ?? emptyExercise,
                                            action,
                                        ),
                                    }))
                                }
                                onProgress={completion.refresh}
                            />
                        )}
                        <section className={styles.quizCard}>
                            <div>
                                <span className={shared.eyebrow}>
                                    {t('chapter.quizEyebrow', { count: QUIZ_QUESTION_COUNT })}
                                </span>
                                <p className={styles.quizText}>
                                    {t('chapter.quizText', {
                                        pass: QUIZ_PASS_SCORE,
                                        count: QUIZ_QUESTION_COUNT,
                                    })}
                                </p>
                            </div>
                            <Button variant="ikincil" to={`/bolumler/${slug}/quiz`}>
                                {t('chapter.quizStart')}
                            </Button>
                        </section>
                    </>
                )}
            </>
        );
    }

    return (
        <Shell>
            <div className={cx(shared.page, styles.layer)}>
                <StarField />
                {body}
            </div>
        </Shell>
    );
}

interface TaskPanelProps {
    slug: string;
    task: Schemas['ChapterTaskResponse'];
    step: Step;
    onStep: (step: Step) => void;
    signedIn: boolean;
    completed: boolean;
    exercise: ExerciseState;
    dispatch: (action: ExerciseAction) => void;
    onProgress: () => Promise<void>;
}

/** Seçili görevin oku · sor · uygula adımları. */
function TaskPanel({
    slug,
    task,
    step,
    onStep,
    signedIn,
    completed,
    exercise,
    dispatch,
    onProgress,
}: TaskPanelProps) {
    const { t } = useTranslation();
    const navigate = useNavigate();
    const [question, setQuestion] = useState('');
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const [before = '', after = ''] = task.exercise.code.split(BLANK);

    function ask(text: string) {
        void navigate(`/sohbet?${new URLSearchParams({ chapter: slug, q: text })}`);
    }

    async function send(request: () => Promise<void>) {
        setBusy(true);
        setFailed(false);
        try {
            await request();
            // Girişsizde sunucu ilerleme tutmaz.
            if (signedIn) await onProgress();
        } catch {
            setFailed(true);
        } finally {
            setBusy(false);
        }
    }

    function award() {
        if (!signedIn || task.progress?.status === 'completed') return undefined;
        if (task.progress?.solutionRevealed) return TASK_POINTS.withSolution;
        const hinted = exercise.hints.length > 0 || (task.progress?.hintsUsed ?? 0) > 0;
        return hinted ? TASK_POINTS.withHint : TASK_POINTS.plain;
    }

    const check = () =>
        send(async () => {
            const points = award();
            const { correct } = await checkTask(slug, task.key, exercise.value);
            dispatch({ type: 'checked', correct, award: points });
        });

    const hint = () =>
        send(async () => {
            const response = await requestHint(slug, task.key, exercise.hints.length);
            dispatch(
                response.isSolution
                    ? { type: 'solved', text: response.text, answer: response.answer ?? '' }
                    : { type: 'hinted', text: response.text },
            );
        });

    return (
        <section className={styles.panel}>
            <TaskSteps
                idPrefix="gorev"
                active={step}
                done={completed ? ['uygula'] : []}
                onPick={onStep}
            />
            <div
                id="gorev-panel"
                role="tabpanel"
                aria-labelledby={`gorev-tab-${step}`}
                className={styles.stepBody}
            >
                {step === 'oku' && (
                    <>
                        <p className={styles.summary}>{task.summary}</p>
                        <p>
                            <a
                                className={styles.docLink}
                                href={`${task.url}#${task.sectionAnchor}`}
                                target="_blank"
                                rel="noreferrer"
                            >
                                {t('chapter.readDoc')}
                            </a>
                        </p>
                    </>
                )}
                {step === 'sor' && (
                    <>
                        <StarterQuestions
                            title={t('chapter.askTitle')}
                            questions={task.starterQuestions}
                            onPick={ask}
                        />
                        <Composer
                            value={question}
                            onChange={setQuestion}
                            onSubmit={() => ask(question.trim())}
                            maxLength={MAX_QUESTION_LENGTH}
                            placeholder={t('chapter.askPlaceholder')}
                            note={t('chapter.askNote')}
                        />
                    </>
                )}
                {step === 'uygula' && (
                    <>
                        {task.progress?.status === 'completed' && exercise.phase === 'bos' && (
                            <p className={styles.muted}>{t('exercise.done')}</p>
                        )}
                        <Exercise
                            title={task.exercise.prompt}
                            before={before}
                            after={after}
                            hintCount={task.exercise.hintCount}
                            state={exercise}
                            busy={busy}
                            onChange={(value) => dispatch({ type: 'typed', value })}
                            onCheck={() => void check()}
                            onRetry={() => dispatch({ type: 'retried' })}
                            onHint={() => void hint()}
                        />
                        {failed && (
                            <Notice tone="hata" live>
                                {t('exercise.failed')}
                            </Notice>
                        )}
                    </>
                )}
            </div>
        </section>
    );
}
