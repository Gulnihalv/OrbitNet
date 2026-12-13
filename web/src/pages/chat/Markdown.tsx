import { memo } from 'react';
import ReactMarkdown from 'react-markdown';
import rehypeHighlight from 'rehype-highlight';
import remarkGfm from 'remark-gfm';
import { CiteChip } from '../../components/CiteChip/CiteChip';
import { CITE_PREFIX, remarkCitations } from './remarkCitations';

interface MarkdownProps {
    text: string;
    citations: number[];
    onCite: (n: number) => void;
}

export const Markdown = memo(function Markdown({ text, citations, onCite }: MarkdownProps) {
    return (
        <ReactMarkdown
            remarkPlugins={[remarkGfm, remarkCitations(citations)]}
            rehypePlugins={[rehypeHighlight]}
            // Model çıktısındaki görsel, dış adrese istek atabilir.
            disallowedElements={['img']}
            components={{
                a: ({ href, children }) => {
                    if (href?.startsWith(CITE_PREFIX)) {
                        const n = Number(href.slice(CITE_PREFIX.length));
                        return (
                            <CiteChip
                                n={n}
                                href={`#kaynak-${n}`}
                                onClick={(event) => {
                                    event.preventDefault();
                                    onCite(n);
                                }}
                            />
                        );
                    }
                    return (
                        <a href={href} target="_blank" rel="noreferrer">
                            {children}
                        </a>
                    );
                },
            }}
        >
            {text}
        </ReactMarkdown>
    );
});
