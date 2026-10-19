import { NextResponse, type NextRequest } from "next/server";
import { defaultLocale, hasLocale, type Locale } from "@/i18n/locales";

// The proxy runs before every page request (it was called "middleware" before Next.js 16).
// Its one job here: make sure every address starts with a language. "/about" → "/no/about" or "/en/about".

export function proxy(request: NextRequest) {
  const { pathname } = request.nextUrl;

  // "/en/about".split("/") → ["", "en", "about"], so the language is part [1].
  if (hasLocale(pathname.split("/")[1] ?? "")) {
    return; // already has a language: carry on to the page
  }

  const locale = preferredLocale(request);
  request.nextUrl.pathname = pathname === "/" ? `/${locale}` : `/${locale}${pathname}`;
  return NextResponse.redirect(request.nextUrl);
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
