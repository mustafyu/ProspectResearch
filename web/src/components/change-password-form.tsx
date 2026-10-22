"use client";

import { useLayoutEffect, useState, type FormEvent } from "react";
import { useSession } from "@/components/session-provider";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import type { SettingsTexts } from "@/i18n/dictionaries";
import { ApiError, changePassword, errorMessage } from "@/lib/api";

// Same minimum as the API's password rule (AccountsSetup.cs in Core), so we can warn before sending.
const MIN_PASSWORD_LENGTH = 10;

type Props = { text: SettingsTexts["password"] };

/**
 * "Change password" on the settings page: the current password, and the new one twice.
 * The user stays logged in here; the API logs them out everywhere else.
 */
export function ChangePasswordForm({ text }: Props) {
  const { me, setMe } = useSession();
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [repeatPassword, setRepeatPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isDone, setIsDone] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Next.js keeps this page alive (hidden) when you navigate away, and shows it again with all its state
  // (see web/CLAUDE.md). So empty the form just before it's hidden: no passwords or old messages left behind.
  useLayoutEffect(() => {
    return () => {
      setCurrentPassword("");
      setNewPassword("");
      setRepeatPassword("");
      setError(null);
      setIsDone(false);
      setIsSubmitting(false);
    };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault(); // stop the browser from reloading the page
    setIsDone(false);

    // Checks we can do here, before asking the API. The API checks everything again anyway.
    if (newPassword !== repeatPassword) {
      setError(text.errors.dontMatch);
      return;
    }
    if (newPassword.length < MIN_PASSWORD_LENGTH) {
      setError(text.errors.tooShort);
      return;
    }

    setError(null);
    setIsSubmitting(true);
    try {
      await changePassword(currentPassword, newPassword);
      setIsDone(true);
      // Empty the fields, so the passwords don't stay on screen.
      setCurrentPassword("");
      setNewPassword("");
      setRepeatPassword("");
    } catch (e) {
      if (e instanceof ApiError && e.status === 401) {
        setMe(null); // the login ran out: the menu shows "Log in" again
      }
      setError(errorText(e, text));
    } finally {
      setIsSubmitting(false); // "finally" runs whether it worked or not
    }
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5">
      {error && (
        <Alert variant="destructive">
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      )}
      {isDone && (
        <Alert>
          <AlertDescription>{text.done}</AlertDescription>
        </Alert>
      )}

      {/* Hidden, but it tells the browser's password manager which account this is, so it updates the right one. */}
      <input type="email" name="username" autoComplete="username" value={me?.email ?? ""} readOnly hidden />

      <div className="grid gap-2">
        <Label htmlFor="current-password">{text.current}</Label>
        <Input
          id="current-password"
          type="password"
          required
          autoComplete="current-password"
          value={currentPassword}
          onChange={(e) => setCurrentPassword(e.target.value)}
          disabled={isSubmitting}
        />
      </div>

      <div className="grid gap-2">
        <Label htmlFor="new-password">{text.new}</Label>
        <Input
          id="new-password"
          type="password"
          required
          minLength={MIN_PASSWORD_LENGTH}
          autoComplete="new-password"
          value={newPassword}
          onChange={(e) => setNewPassword(e.target.value)}
          disabled={isSubmitting}
        />
        <p className="text-xs text-muted-foreground">{text.newHint}</p>
      </div>

      <div className="grid gap-2">
        <Label htmlFor="repeat-password">{text.repeat}</Label>
        <Input
          id="repeat-password"
          type="password"
          required
          autoComplete="new-password"
          value={repeatPassword}
          onChange={(e) => setRepeatPassword(e.target.value)}
          disabled={isSubmitting}
        />
      </div>

      <Button type="submit" className="justify-self-start" disabled={isSubmitting}>
        {isSubmitting ? text.submitting : text.submit}
      </Button>
    </form>
  );
}

// Turns a failed password change into a message for the user.
function errorText(error: unknown, text: SettingsTexts["password"]): string {
  if (!(error instanceof ApiError)) {
    return errorMessage(error);
  }
  if (error.status === 429) return text.errors.tooManyAttempts; // the rate limit (10 tries a minute)
  if (error.status === 401) return text.errors.loggedOut;
  if (error.codes.includes("PasswordMismatch")) return text.errors.wrongPassword;
  if (error.codes.includes("PasswordTooShort")) return text.errors.tooShort;
  if (error.codes.length === 0) return errorMessage(error); // e.g. "Couldn't reach the server"
  return text.errors.generic;
}
