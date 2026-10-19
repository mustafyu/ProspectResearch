import { NextResponse, type NextRequest } from "next/server";
import { defaultLocale, hasLocale, type Locale } from "@/i18n/locales";

// The proxy runs before every page request (it was called "middleware" before Next.js 16). Two jobs:
// 1. Make sure every address starts with a language. "/about" → "/no/about" or "/en/about".
// 2. Send visitors who aren't logged in away from the logged-in pages (/no/app/...) to the front page.

// The login cookie's name. It must match CookieName in src/ProspectResearch.Api/Auth/AuthSetup.cs.
const AUTH_COOKIE = "ProspectResearch.Auth";

export function proxy(request: NextRequest) {
  const { pathname } = request.nextUrl;

  // "/en/app/search".split("/") → ["", "en", "app", "search"], so the language is part [1].
  const parts = pathname.split("/");
  const lang = parts[1] ?? "";

  if (!hasLocale(lang)) {
    const locale = preferredLocale(request);
    request.nextUrl.pathname = pathname === "/" ? `/${locale}` : `/${locale}${pathname}`;
    return NextResponse.redirect(request.nextUrl);
  }

  // No login cookie on a logged-in page: go to the front page in the same language.
  // This only checks that the cookie is there, not that it's still valid: that's the C# API's job,
  // and it answers 401 to every search request without a valid login (the pages then say so).
  const isAppPage = parts[2] === "app";
  if (isAppPage && !request.cookies.has(AUTH_COOKIE)) {
    request.nextUrl.pathname = `/${lang}`;
    request.nextUrl.search = ""; // drop "?..." from the old address
    return NextResponse.redirect(request.nextUrl);
  }

  // Otherwise carry on to the page.
}

// Picks the language from the browser's "Accept-Language" header, e.g. "nb-NO,nb;q=0.9,en;q=0.8".
// Browsers list languages in order of preference, so the first one we support wins.
function preferredLocale(request: NextRequest): Locale {
  const header = request.headers.get("accept-language") ?? "";

  for (const part of header.split(",")) {
    // "nb-NO;q=0.9" → "nb"
    const code = part.split(";")[0].trim().toLowerCase().split("-")[0];
    if (code === "en") return "en";
    if (code === "nb" || code === "nn" || code === "no") return "no"; // Bokmål, Nynorsk, Norwegian
  }

  return defaultLocale;
}

export const config = {
  // Run for page addresses only: skip Next.js's own files (/_next/...), the API (/api/..., forwarded to
  // the C# API, see next.config.ts) and anything with a dot, like favicon.ico or images.
  matcher: ["/((?!_next|api/|.*\\..*).*)"],
};
