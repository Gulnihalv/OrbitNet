// Tek kutu (24), tek kalınlık, yuvarlak uç.
function Icon({ paths, size = 22 }: { paths: string[]; size?: number }) {
    return (
        <svg
            width={size}
            height={size}
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth={2.4}
            strokeLinecap="round"
            strokeLinejoin="round"
            aria-hidden="true"
        >
            {paths.map((d) => (
                <path key={d} d={d} />
            ))}
        </svg>
    );
}

export const ArrowIcon = ({ size }: { size?: number }) => (
    <Icon size={size} paths={['M5 12h14', 'M13 6l6 6-6 6']} />
);
export const MenuIcon = ({ size }: { size?: number }) => (
    <Icon size={size} paths={['M4 7h16', 'M4 12h16', 'M4 17h16']} />
);
export const CloseIcon = ({ size }: { size?: number }) => (
    <Icon size={size} paths={['M6 6l12 12', 'M18 6L6 18']} />
);
