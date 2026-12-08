/**
 * The site's logo: an orange map pin (a place where work just happened). Drawn inline as SVG, so it's sharp
 * at any size and needs no extra download. Used next to the name in the menu (site-header.tsx); the
 * browser-tab icon is the same pin in src/app/icon.svg (and src/app/apple-icon.png for phones' home screens).
 * The colour is the logo's own orange, not the "brand" token: the logo file decides it.
 */
export function Logo({ className }: { className?: string }) {
  return (
    // aria-hidden: the name next to it already says what it is, so screen readers skip the picture.
    <svg viewBox="262 130 104 200" aria-hidden="true" focusable="false" className={className}>
      <circle cx="314" cy="183" r="44" fill="#F67400" />
      <path d="M296 218 C306 228 306 248 311.5 302 Q314 308 316.5 302 C322 248 322 228 332 218 Z" fill="#F67400" />
      <ellipse cx="314" cy="322" rx="18" ry="3.5" fill="#F67400" />
    </svg>
  );
}
