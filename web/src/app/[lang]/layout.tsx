import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { Geist, Geist_Mono } from "next/font/google";
import { SessionProvider } from "@/components/session-provider";
import { SiteFooter } from "@/components/site-footer";
import { SiteHeader } from "@/components/site-header";
import { getDictionary } from "@/i18n/dictionaries";
import { hasLocale, locales } from "@/i18n/locales";
import "../globals.css";

const geistSans = Geist({
  variable: "--font-geist-sans",
  subsets: ["latin"],
});

const geistMono = Geist_Mono({
  variable: "--font-geist-mono",
  subsets: ["latin"],
});

// The "[lang]" folder name means this part of the address is a value: /no/... or /en/...
// Next.js hands it to every layout and page inside the folder as params.lang.

// Build both language versions ahead of time.
export function generateStaticParams() {
  return locales.map((lang) => ({ lang }));
}

// The browser tab title and search-engine description, in the page's language.
export async function generateMetadata({ params }: LayoutProps<"/[lang]">): Promise<Metadata> {
  const { lang } = await params;
  if (!hasLocale(lang)) return {};

  const dict = await getDictionary(lang);
  return { title: dict.site.name, description: dict.site.description };
}

// The frame around every page: the <html> element in the right language, and the menu at the top.
export default async function RootLayout({ children, params }: LayoutProps<"/[lang]">) {
  const { lang } = await params;
  if (!hasLocale(lang)) notFound(); // e.g. /fr/... → "page not found"

  const dict = await getDictionary(lang);

  return (
    <html lang={lang} className={`${geistSans.variable} ${geistMono.variable} h-full antialiased`}>
      <body className="min-h-full flex flex-col">
        {/* Shares "who is logged in" with every page and the menu (see session-provider.tsx). */}
        <SessionProvider>
          <SiteHeader lang={lang} dict={dict} />
          {children}
          <SiteFooter lang={lang} dict={dict} />
        </SessionProvider>
      </body>
    </html>
  );
}
