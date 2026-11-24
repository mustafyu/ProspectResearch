"use client";

import { useLayoutEffect, useState, type FormEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useSession } from "@/components/session-provider";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import type { LoginTexts } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import { ApiError, errorMessage, login } from "@/lib/api";

type Props = { lang: Locale; text: LoginTexts };

/**
 * The login form: email + password. On success the API sets the login cookie and we go to the
 * search page. On failure it shows why, in the page's language.
 */
export function LoginForm({ lang, text }: Props) {
  const router = useRouter();
  const { setMe } = useSession();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Next.js keeps this page alive (hidden) when you navigate away, and shows it again with all its state
  // (see web/CLAUDE.md). So empty the form just before it's hidden: otherwise, after logging out, the login
  // page would still show "Logging in…" with a locked button, and the last email and password filled in.
  useLayoutEffect(() => {
    return () => {
      setEmail("");
      setPassword("");
      setError(null);
      setIsSubmitting(false);
    };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault(); // stop the browser from reloading the page
    setError(null);
    setIsSubmitting(true);

    try {
      const me = await login(email.trim(), password);
      setMe(me); // tell the rest of the page (e.g. the menu) who is logged in now
      router.push(`/${lang}/app/search`);
    } catch (e) {
      setError(loginErrorText(e, text));
      setIsSubmitting(false);
    }
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5">
      {error && (
        <Alert variant="destructive">
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      )}

      <div className="grid gap-2">
        <Label htmlFor="email">{text.email}</Label>
        {/* autoComplete lets the browser's password manager fill in and save the login. */}
        <Input
          id="email"
          type="email"
          autoComplete="email"
          required
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          disabled={isSubmitting}
        />
      </div>

      <div className="grid gap-2">
        <Label htmlFor="password">{text.password}</Label>
        <Input
          id="password"
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          disabled={isSubmitting}
        />
      </div>

      <Button type="submit" size="lg" className="h-10" disabled={isSubmitting}>
        {isSubmitting ? text.submitting : text.submit}
      </Button>

      <div className="grid gap-1 text-sm text-muted-foreground">
        <p>
          {text.haveInvite}{" "}
          <Link href={`/${lang}/signup`} className="underline underline-offset-4">
            {text.signupLink}
          </Link>
        </p>
        <p>
          {text.noAccount}{" "}
          <Link href={`/${lang}/contact`} className="underline underline-offset-4">
            {text.requestAccess}
          </Link>
        </p>
      </div>
    </form>
  );
}

// Turns a failed login into a message for the user, based on the API's status and error codes.
function loginErrorText(error: unknown, text: LoginTexts): string {
  if (error instanceof ApiError) {
    if (error.status === 429) return text.errors.tooManyAttempts; // the rate limit (10 tries a minute)
    if (error.codes.includes("lockedOut")) return text.errors.lockedOut;
    if (error.codes.includes("invalidCredentials")) return text.errors.invalidCredentials;
  }
  return errorMessage(error); // anything else, e.g. "Couldn't reach the server"
}
