import type { Root } from 'mdast';
import { findAndReplace } from 'mdast-util-find-and-replace';

export const CITE_PREFIX = '#cite-';

/**
 * Metindeki [n] işaretlerini atıf bağlantısına çevirir. Kod bloklarına dokunmaz;
 * kaynağı olmayan numara düz metin kalır.
 */
export function remarkCitations(numbers: number[]) {
    return () => (tree: Root) => {
        findAndReplace(tree, [
            /\[(\d+)\]/g,
            (match: string, digits: string) =>
                numbers.includes(Number(digits))
                    ? {
                          type: 'link' as const,
                          url: `${CITE_PREFIX}${digits}`,
                          children: [{ type: 'text' as const, value: digits }],
                      }
                    : match,
        ]);
    };
}
