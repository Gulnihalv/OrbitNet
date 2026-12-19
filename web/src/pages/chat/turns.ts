import type { Schemas } from '../../api/client';
import type { ChatEvent } from '../../lib/chatEvents';

/** Bir soru ve ona verilen cevap. Arayüz durumu; API tipi değildir. */
export interface Turn {
    key: string;
    question: string;
    answer: string;
    citations: Schemas['Citation'][];
    status: 'streaming' | 'done' | 'refusal' | 'error' | 'limit' | 'stopped';
    errorCode?: string;
    /** Akış delta'lardan sonra koptu; cevap yarım. */
    interrupted?: boolean;
    /** Geri bildirim için; yalnızca kaydedilmiş cevapta vardır. */
    messageId?: string;
}

export function newTurn(key: string, question: string): Turn {
    return { key, question, answer: '', citations: [], status: 'streaming' };
}

export function applyEvent(turn: Turn, event: ChatEvent): Turn {
    switch (event.type) {
        case 'meta':
            return { ...turn, messageId: event.data.messageId };
        case 'citations':
            return { ...turn, citations: event.data };
        case 'delta':
            return { ...turn, answer: turn.answer + event.data.text };
        case 'refusal':
            return { ...turn, status: 'refusal' };
        case 'done':
            return turn.status === 'refusal' ? turn : { ...turn, status: 'done' };
        case 'error':
            return {
                ...turn,
                interrupted: turn.answer !== '',
                status: event.data.code === 'limit' ? 'limit' : 'error',
                errorCode: event.data.code,
            };
    }
}

/** Kaydedilmiş sohbet: her kullanıcı mesajı, ardından gelen cevapla eşleşir. */
export function turnsFromMessages(messages: Schemas['MessageResponse'][]): Turn[] {
    return messages.flatMap<Turn>((message, i) => {
        if (message.role !== 'user') return [];
        const reply = messages[i + 1];
        const base = newTurn(message.id, message.content);

        if (!reply || reply.role !== 'assistant') return [{ ...base, status: 'error' }];

        return [
            {
                ...base,
                answer: reply.content,
                citations: reply.citations,
                messageId: reply.id,
                // Boş içerik, kaynakta bulunamayan soru demektir.
                status: reply.content === '' ? 'refusal' : 'done',
                interrupted: !reply.isComplete,
            },
        ];
    });
}
