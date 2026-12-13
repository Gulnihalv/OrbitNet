export interface SseMessage {
    event: string;
    data: string;
}

/**
 * Parça parça gelen text/event-stream metnini olaylara ayırır. Satır ve olay sınırları
 * parça ortasına denk gelebilir; yarım kalan kısım bir sonraki çağrıya saklanır.
 */
export function createSseParser(onMessage: (message: SseMessage) => void) {
    let buffer = '';
    let event = '';
    let data: string[] = [];

    function line(text: string) {
        if (text === '') {
            if (data.length > 0) onMessage({ event: event || 'message', data: data.join('\n') });
            event = '';
            data = [];
            return;
        }
        if (text.startsWith(':')) return;

        const colon = text.indexOf(':');
        const field = colon === -1 ? text : text.slice(0, colon);
        let value = colon === -1 ? '' : text.slice(colon + 1);
        if (value.startsWith(' ')) value = value.slice(1);

        if (field === 'event') event = value;
        else if (field === 'data') data.push(value);
    }

    return {
        push(chunk: string) {
            buffer += chunk;
            // Sondaki tek \r, sonraki parçadaki \n ile bir çift olabilir.
            const held = buffer.endsWith('\r') ? '\r' : '';
            const lines = buffer.slice(0, buffer.length - held.length).split(/\r\n|\r|\n/);
            buffer = lines.pop()! + held;
            lines.forEach(line);
        },
    };
}
