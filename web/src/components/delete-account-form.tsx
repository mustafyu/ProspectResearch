"use client";

import { useLayoutEffect, useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { useSession } from "@/components/session-provider";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import type { SettingsTexts } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import { ApiError, deleteAccount, errorMessage } from "@/lib/api";

type Props = { lang: Locale; text: SettingsTexts["delete"] };

/**
 * "Delete account" on the settings page. The password confirms it, so nobody can delete the account
 * from a computer that was left logged in. Afterwards the user is logged out and sent to the front page.
 */
export function DeleteAccountForm({ lang, text }: Props) {
  const router = useRouter();
  const { me, setMe } = useSession();
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Next.js keeps this page alive (hidden) when you navigate away, and shows it again with all its state
  // (see web/CLAUDE.md). So empty the form just before it's hidden: no password or old messages left behind.
  useLayoutEffect(() => {
    return () => {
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
      await deleteAccount(password);
      // The account is gone and the API deleted the login cookie: forget the user here too, and leave.
      setMe(null);
      router.push(`/${lang}`);
    } catch (e) {
      if (e instanceof ApiError && e.status === 401) {
        setMe(null); // the login ran out: the menu shows "Log in" again
      }
      setError(errorText(e, text));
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

      {/* Hidden, but it tells the browser's password manager which account this password belongs to. */}
      <input type="email" name="username" autoComplete="username" value={me?.email ?? ""} readOnly hidden />

      <div className="grid gap-2">
        <Label htmlFor="delete-password">{text.password}</Label>
        <Input
          id="delete-password"
          type="password"
          required
          autoComplete="current-password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          disabled={isSubmitting}
        />
      </div>

      {/* A plain outline button, not a red one: the password above already makes it a deliberate step,
          and the section's own heading and text say what it does. */}
      <Button type="submit" variant="outline" className="justify-self-start" disabled={isSubmitting}>
        {isSubmitting ? text.submitting : text.submit}
      </Button>
    </form>
  );
}

// Turns a failed delete into a message for the user.
function errorText(error: unknown, text: SettingsTexts["delete"]): string {
  if (!(error instanceof ApiError)) {
    return errorMessage(error);
  }
  if (error.status === 429) return text.errors.tooManyAttempts; // the rate limit (10 tries a minute)
  if (error.status === 401) return text.errors.loggedOut;
  if (error.codes.includes("PasswordMismatch")) return text.errors.wrongPassword;
  if (error.codes.length === 0) return errorMessage(error); // e.g. "Couldn't reach the server"
  return text.errors.generic;
}
