"use client";

import { useEffect, useId, useState } from "react";
import type { ReactNode } from "react";

type Props = { openLabel: string; closeLabel: string; children: ReactNode };

/**
 * The menu on phones and small tablets (site-header.tsx shows it below the "lg" width, where the full
 * menu would wrap over several lines). A "Meny" button opens the links in a panel under the top bar.
 * A text button like the rest of the menu, no icon. The links themselves are passed in as children, so
 * they're the same ones the computer menu shows.
 * It closes when a link inside is tapped (the page changes, but this header stays), and on Escape.
 */
export function MobileMenu({ openLabel, closeLabel, children }: Props) {
  const [open, setOpen] = useState(false);
  const panelId = useId();

  // Escape closes the panel, like most menus.
  useEffect(() => {
    if (!open) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === "Escape") setOpen(false);
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [open]);

  return (
    <>
      {/* aria-expanded + aria-controls tell screen readers that this button shows and hides the panel. */}
      <button
        type="button"
        aria-expanded={open}
        aria-controls={panelId}
        onClick={() => setOpen(!open)}
        className="ml-auto -my-2 py-2 text-sm font-medium"
      >
        {open ? closeLabel : openLabel}
      </button>

      {/* "basis-full" puts the panel on its own line under the top bar (the bar wraps). A click anywhere
          inside, e.g. on a link, closes it. */}
      {open && (
        <div id={panelId} onClick={() => setOpen(false)} className="grid basis-full justify-items-start gap-4 border-t pt-4 pb-2">
          {children}
        </div>
      )}
    </>
  );
}
