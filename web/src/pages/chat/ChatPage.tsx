import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useEffectEvent, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router';
import {
    useChapter,
    useChapters,
    useConversation,
    useConversations,
    useMe,
    type Schemas,
} from '../../api/client';
import { Button } from '../../components/Button/Button';
import { ChatList } from '../../components/ChatList/ChatList';
import { Composer } from '../../components/Composer/Composer';
import { Notice } from '../../components/Notice/Notice';
import { SourceCard } from '../../components/SourceCard/SourceCard';
import { StarField } from '../../components/StarField/StarField';
import { StarterQuestions } from '../../components/StarterQuestions/StarterQuestions';
import { relativeDay } from '../../lib/relativeDay';
import { taskState } from '../../lib/taskState';
import { useChatStream } from '../../lib/useChatStream';
import { useMediaQuery, usePhone } from '../../lib/useMediaQuery';
import { Shell } from '../Shell';
import { AnswerTurn } from './AnswerTurn';
import { Drawer } from './Drawer';
import { applyEvent, newTurn, turnsFromMessages, type Turn } from './turns';
import styles from './ChatPage.module.css';

const MAX_MESSAGE_LENGTH = 4000;

type SessionState = { session?: string } | null;

interface Session {
    /** Adres değişiminin yeni bir sohbet mi, kendi yönlendirmemiz mi olduğunu ayırır. */
    seen: string;
    /** Her sıfırlamada artar; eski akış iptal edilir. */
    token: number;
    conversationId?: string;
    turns: Turn[];
    hydrated: boolean;
}

export function ChatPage() {
    const { t } = useTranslation();
    const { conversationId: routeId } = useParams();
    const location = useLocation();
    const navigate = useNavigate();
    const [params] = useSearchParams();
    const queryClient = useQueryClient();
    const { start, cancel, isStreaming } = useChatStream();

    // Adresten "q" silinirken oturum aynı kalır.
    const identity = routeId ?? `new:${(location.state as SessionState)?.session ?? location.key}`;
    const [session, setSession] = useState<Session>(() => ({
        seen: identity,
        token: 0,
        conversationId: routeId,
        turns: [],
        hydrated: !routeId,
    }));
    if (session.seen !== identity) {
        setSession(
            routeId && routeId === session.conversationId
                ? { ...session, seen: identity }
                : {
                      seen: identity,
                      token: session.token + 1,
                      conversationId: routeId,
                      turns: [],
                      hydrated: !routeId,
                  },
        );
    }
    useEffect(() => cancel, [session.token, cancel]);

    const conversation = useConversation(session.conversationId, !session.hydrated);
    if (!session.hydrated && conversation.data && conversation.data.id === session.conversationId) {
        setSession({
            ...session,
            hydrated: true,
            turns: turnsFromMessages(conversation.data.messages),
        });
    }

    const me = useMe();
    const signedIn = !!me.data;
    const conversations = useConversations(signedIn);
    const chapterSlug = params.get('chapter') ?? conversation.data?.chapterId ?? null;
    const chapters = useChapters();
    const chapter = useChapter(chapterSlug);
    const summary = chapters.data?.find((c) => c.slug === chapterSlug);

    const [draft, setDraft] = useState('');
    const [drawerOpen, setDrawerOpen] = useState(false);
    const [selected, setSelected] = useState<{ turnKey: string; n: number; seq: number }>();
    const phone = usePhone();
    const narrow = useMediaQuery('(max-width: 1080px)');
    const endRef = useRef<HTMLDivElement>(null);
    const nextKey = useRef(0);

    const lastTurn = session.turns.at(-1);
    // Akış sürerken sayfa sonu izlenir; kullanıcı yukarı kaydırdıysa rahat bırakılır.
    useEffect(() => {
        const nearBottom =
            window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 200;
        if (nearBottom) endRef.current?.scrollIntoView?.({ block: 'end' });
    }, [lastTurn?.answer, lastTurn?.status]);

    // Bölüm sayfasındaki "Sor" adımı soruyu adresle getirir; bir kez gönderilir.
    const asked = params.get('q')?.trim().slice(0, MAX_MESSAGE_LENGTH);
    const sendAsked = useEffectEvent((question: string) => {
        const rest = new URLSearchParams(location.search);
        rest.delete('q');
        const search = `?${rest}`;
        void navigate(
            { pathname: location.pathname, search },
            { replace: true, state: { session: identity.replace(/^new:/, '') } },
        );
        send(question, search);
    });
    useEffect(() => {
        if (!asked || routeId) return;
        const timer = setTimeout(() => sendAsked(asked));
        return () => clearTimeout(timer);
    }, [asked, routeId]);

    function send(question: string, search = location.search) {
        const key = `local-${nextKey.current++}`;
        const token = session.token;
        const request: Schemas['ChatRequest'] = {
            message: question,
            conversationId: session.conversationId,
            chapterId: chapterSlug,
        };
        const update = (change: (turn: Turn) => Turn) =>
            setSession((s) =>
                s.token === token
                    ? { ...s, turns: s.turns.map((x) => (x.key === key ? change(x) : x)) }
                    : s,
            );

        setSession((s) => ({ ...s, hydrated: true, turns: [...s.turns, newTurn(key, question)] }));
        setSelected(undefined);
        requestAnimationFrame(() => endRef.current?.scrollIntoView?.({ block: 'end' }));

        void start(request, (event) => {
            update((turn) => applyEvent(turn, event));
            if (event.type === 'meta' && !session.conversationId) {
                setSession((s) =>
                    s.token === token ? { ...s, conversationId: event.data.conversationId } : s,
                );
                void navigate(
                    { pathname: `/sohbet/${event.data.conversationId}`, search },
                    { replace: true },
                );
            }
            if (event.type === 'meta' || event.type === 'done') {
                void queryClient.invalidateQueries({ queryKey: ['conversations'] });
            }
            if (event.type === 'meta' || event.type === 'error') {
                void queryClient.invalidateQueries({ queryKey: ['limits'] });
            }
        });
    }

    function stop() {
        cancel();
        setSession((s) => ({
            ...s,
            turns: s.turns.map((x) =>
                x.status === 'streaming' ? { ...x, status: 'stopped' as const } : x,
            ),
        }));
    }

    function submit() {
        send(draft.trim());
        setDraft('');
    }

    // Kaynak paneli, tıklanan rozetin cevabını; yoksa son kaynaklı cevabı gösterir.
    const sourceTurn =
        session.turns.find((x) => x.key === selected?.turnKey) ??
        session.turns.findLast((x) => x.citations.length > 0 && x.status !== 'refusal');

    useEffect(() => {
        if (!selected) return;
        const card = document.getElementById(`kaynak-${selected.n}`);
        card?.scrollIntoView?.({ block: 'nearest' });
        card?.focus();
    }, [selected, drawerOpen]);

    function openPanels() {
        setSelected(undefined);
        setDrawerOpen(true);
    }

    function cite(turnKey: string, n: number) {
        setSelected((s) => ({ turnKey, n, seq: (s?.seq ?? 0) + 1 }));
        if (narrow) setDrawerOpen(true);
    }

    const history = signedIn && (
        <ChatList
            newChatTo={chapterSlug ? `/sohbet?chapter=${chapterSlug}` : '/sohbet'}
            onSelect={() => setDrawerOpen(false)}
            items={(conversations.data ?? []).map((c) => ({
                id: c.id,
                title: c.title || t('chat.untitled'),
                time: relativeDay(c.lastMessageAt),
                to: `/sohbet/${c.id}`,
                active: c.id === session.conversationId,
            }))}
        />
    );
    const sources = (
        <aside className={styles.sources} aria-label={t('chat.sourcesTitle')}>
            <h2 className={styles.heading}>{t('chat.sourcesTitle')}</h2>
            {sourceTurn && sourceTurn.citations.length > 0 ? (
                sourceTurn.citations.map((c) => (
                    <SourceCard
                        key={c.chunkId}
                        n={c.n}
                        id={`kaynak-${c.n}`}
                        title={c.title}
                        path={c.headingPath}
                        quote={c.snippet}
                        href={c.url}
                    />
                ))
            ) : (
                <p className={styles.empty}>{t('chat.sourcesEmpty')}</p>
            )}
        </aside>
    );

    const starters = chapter.data
        ? chapter.data.tasks.flatMap((task) => task.starterQuestions.slice(0, 1))
        : chapterSlug
          ? []
          : t('chat.starters', { returnObjects: true });
    const voices = t('chat.voices', { returnObjects: true });
    const loading = !session.hydrated && conversation.isPending;
    const failed = !session.hydrated && conversation.isError;

    return (
        <Shell onMenu={openPanels} menuOpen={drawerOpen}>
            <div className={signedIn ? styles.page : `${styles.page} ${styles.anonymous}`}>
                <StarField />
                <h1 className="sr-only">{t('chat.heading')}</h1>
                {!narrow && history && <div>{history}</div>}
                <div className={styles.flow}>
                    {narrow && !phone && (
                        <div>
                            <Button variant="sessiz" onClick={openPanels}>
                                {t('chat.panels')}
                            </Button>
                        </div>
                    )}
                    {summary && (
                        <div className={styles.chapter}>
                            <div className={styles.chapterTop}>
                                <span className={styles.chapterLabel}>
                                    {t('chat.activeChapter', {
                                        number: summary.ordinal,
                                        done: summary.tasksCompleted,
                                        total: summary.taskCount,
                                    })}
                                </span>
                                <Button variant="sessiz" to={`/bolumler/${summary.slug}`}>
                                    {t('chat.backToChapter')}
                                </Button>
                            </div>
                            {chapter.data && (
                                <ul className={styles.tasks}>
                                    {chapter.data.tasks.map((task, i) => {
                                        const state = taskState(task.progress);
                                        return (
                                            <li key={task.key}>
                                                <Link
                                                    to={`/bolumler/${summary.slug}?task=${encodeURIComponent(task.key)}`}
                                                >
                                                    <span>
                                                        {t('chat.taskRow', {
                                                            number: i + 1,
                                                            goal: task.goal,
                                                        })}
                                                    </span>
                                                    <span className={styles[state]}>
                                                        {t(`chat.taskState.${state}`)}
                                                    </span>
                                                </Link>
                                            </li>
                                        );
                                    })}
                                </ul>
                            )}
                        </div>
                    )}
                    {loading && <p className={styles.empty}>{t('app.loading')}</p>}
                    {failed && (
                        <Notice tone="bilgi" action={{ label: t('chat.newChat'), to: '/sohbet' }}>
                            {t('chat.loadFailed')}
                        </Notice>
                    )}
                    {session.hydrated && session.turns.length === 0 && starters.length > 0 && (
                        <StarterQuestions
                            title={t('chat.startersTitle')}
                            questions={starters}
                            onPick={send}
                        />
                    )}
                    {session.turns.map((turn, i) => (
                        <AnswerTurn
                            key={turn.key}
                            turn={turn}
                            voice={voices[i % voices.length]!}
                            onCite={cite}
                            onStop={stop}
                            signedIn={signedIn}
                            onQuiz={
                                summary && (() => void navigate(`/bolumler/${summary.slug}/quiz`))
                            }
                            onRetry={
                                i === session.turns.length - 1 && !isStreaming
                                    ? () => {
                                          setSession((s) => ({
                                              ...s,
                                              turns: s.turns.slice(0, -1),
                                          }));
                                          send(turn.question);
                                      }
                                    : undefined
                            }
                        />
                    ))}
                    <div ref={endRef} className={styles.composer}>
                        <Composer
                            value={draft}
                            onChange={setDraft}
                            onSubmit={submit}
                            disabled={isStreaming || loading || failed}
                            maxLength={MAX_MESSAGE_LENGTH}
                        />
                    </div>
                </div>
                {!narrow && sources}
            </div>
            {narrow && drawerOpen && (
                <Drawer
                    focusId={selected && `kaynak-${selected.n}`}
                    onClose={() => setDrawerOpen(false)}
                >
                    {history}
                    {sources}
                </Drawer>
            )}
        </Shell>
    );
}
