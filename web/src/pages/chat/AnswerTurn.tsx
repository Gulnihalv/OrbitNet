import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { sendFeedback } from '../../api/client';
import { LinqMessage, type MessageAction } from '../../components/LinqMessage/LinqMessage';
import { Notice } from '../../components/Notice/Notice';
import { UserBubble } from '../../components/UserBubble/UserBubble';
import { Markdown } from './Markdown';
import type { Turn } from './turns';
import styles from './ChatPage.module.css';

interface AnswerTurnProps {
    turn: Turn;
    voice: string;
    onCite: (turnKey: string, n: number) => void;
    onRetry?: () => void;
    onStop: () => void;
    /** Yalnızca sohbetin bir bölümü varsa. */
    onQuiz?: () => void;
    /** Limit dolunca girişsize giriş önerilir; girişli kullanıcı için yapabileceği bir şey yoktur. */
    signedIn: boolean;
}

export function AnswerTurn({
    turn,
    voice,
    onCite,
    onRetry,
    onStop,
    onQuiz,
    signedIn,
}: AnswerTurnProps) {
    const { t } = useTranslation();
    const [rating, setRating] = useState<1 | -1>();
    const [feedbackFailed, setFeedbackFailed] = useState(false);

    async function rate(value: 1 | -1) {
        if (!turn.messageId || rating === value) return;
        setRating(value);
        setFeedbackFailed(false);
        try {
            await sendFeedback(turn.messageId, { rating: value });
        } catch {
            setRating(undefined);
            setFeedbackFailed(true);
        }
    }

    const streaming = turn.status === 'streaming';
    const actions: MessageAction[] = streaming
        ? [{ label: t('chat.stop'), onClick: onStop }]
        : turn.status === 'done' && turn.messageId && !turn.interrupted
          ? [
                ...(onQuiz ? [{ label: t('chat.makeQuiz'), onClick: onQuiz }] : []),
                { label: t('chat.helpful'), onClick: () => void rate(1), pressed: rating === 1 },
                {
                    label: t('chat.notHelpful'),
                    onClick: () => void rate(-1),
                    pressed: rating === -1,
                },
            ]
          : [];
    const retry = onRetry && { label: t('chat.retry'), onClick: onRetry };

    return (
        <>
            <UserBubble>{turn.question}</UserBubble>
            {(streaming || turn.answer !== '') && (
                <LinqMessage voice={voice} streaming={streaming} actions={actions}>
                    <Markdown
                        text={turn.answer}
                        citations={turn.citations.map((c) => c.n)}
                        onCite={(n) => onCite(turn.key, n)}
                    />
                </LinqMessage>
            )}
            <p className={styles.feedback} role="status">
                {feedbackFailed ? t('chat.feedbackFailed') : rating ? t('chat.feedbackThanks') : ''}
            </p>
            {turn.interrupted && <p className={styles.stopped}>{t('chat.interrupted')}</p>}
            {turn.status === 'stopped' && <p className={styles.stopped}>{t('chat.stopped')}</p>}
            {turn.status === 'refusal' && (
                <Notice tone="sinyal" live>
                    {t('chat.refusal')}
                </Notice>
            )}
            {turn.status === 'error' && (
                <Notice tone="hata" live action={turn.errorCode === 'budget' ? undefined : retry}>
                    {t(
                        turn.errorCode === 'llm_unavailable'
                            ? 'chat.errorLlm'
                            : turn.errorCode === 'budget'
                              ? 'chat.budget'
                              : 'chat.errorGeneric',
                    )}
                </Notice>
            )}
            {turn.status === 'limit' && (
                <Notice
                    tone="limit"
                    live
                    action={signedIn ? undefined : { label: t('chat.limitAction'), to: '/giris' }}
                >
                    {t(signedIn ? 'chat.limitSignedIn' : 'chat.limit')}
                </Notice>
            )}
        </>
    );
}
