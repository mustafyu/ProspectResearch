"use client";

import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { getMe, type Me } from "@/lib/api";

// Who is logged in, shared with every component on the page through a React "context":
// any component can read it with useSession(), without passing it down as props.
type Session = {
  me: Me | null;       // the logged-in user, or null if nobody is
  isLoading: boolean;  // true until we've asked the API for the first time
  setMe: (me: Me | null) => void; // call after logging in or out, so the whole page updates at once
};

const SessionContext = createContext<Session | null>(null);

/**
 * Wraps the whole site (see app/[lang]/layout.tsx). When the site opens in the browser, it asks the API
 * "who am I?" once. The login cookie itself is HttpOnly, so JavaScript can't read it: asking the API
 * is the only way to know.
 */
export function SessionProvider({ children }: { children: ReactNode }) {
  const [me, setMe] = useState<Me | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;

    getMe()
      .then((user) => {
        if (!cancelled) setMe(user);
      })
      // If the API can't be reached, treat it as "not logged in". Pages that need the API
      // show their own error message.
      .catch(() => {
        if (!cancelled) setMe(null);
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, []);

  return <SessionContext.Provider value={{ me, isLoading, setMe }}>{children}</SessionContext.Provider>;
}

/** Who is logged in. Use it in any client component inside SessionProvider. */
export function useSession(): Session {
  const session = useContext(SessionContext);
  if (session === null) {
    throw new Error("useSession must be used inside <SessionProvider>.");
  }
  return session;
}
