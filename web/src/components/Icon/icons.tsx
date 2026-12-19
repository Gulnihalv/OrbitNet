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
export const LogoutIcon = ({ size }: { size?: number }) => (
    <Icon size={size} paths={['M10 4H5v16h5', 'M16 8l4 4-4 4', 'M20 12H9']} />
);
export const MenuIcon = ({ size }: { size?: number }) => (
    <Icon size={size} paths={['M4 7h16', 'M4 12h16', 'M4 17h16']} />
);
export const CloseIcon = ({ size }: { size?: number }) => (
    <Icon size={size} paths={['M6 6l12 12', 'M18 6L6 18']} />
);
export const CheckIcon = ({ size }: { size?: number }) => (
    <Icon size={size} paths={['M5 12l5 5L20 7']} />
);
export const RetryIcon = ({ size }: { size?: number }) => (
    <Icon size={size} paths={['M20 11a8 8 0 1 0-2.3 5.7', 'M20 5v6h-6']} />
);
export const BulbIcon = ({ size }: { size?: number }) => (
    <Icon
        size={size}
        paths={['M9 18h6', 'M10 21h4', 'M12 3a6 6 0 0 1 4 10.5V16H8v-2.5A6 6 0 0 1 12 3z']}
    />
);
export const SunIcon = ({ size }: { size?: number }) => (
    <Icon
        size={size}
        paths={[
            'M12 8a4 4 0 1 0 0 8a4 4 0 0 0 0-8z',
            'M12 2v2M12 20v2M4 12H2M22 12h-2M5 5l1.5 1.5M17.5 17.5L19 19M19 5l-1.5 1.5M6.5 17.5L5 19',
        ]}
    />
);
export const MoonIcon = ({ size }: { size?: number }) => (
    <Icon size={size} paths={['M20 14.5A8.5 8.5 0 0 1 9.5 4a8.5 8.5 0 1 0 10.5 10.5z']} />
);
