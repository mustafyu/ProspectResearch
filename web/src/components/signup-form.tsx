"use client";

import { useLayoutEffect, useState, type FormEvent, type ReactNode } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useSession } from "@/components/session-provider";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import type { SignupTexts } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import { ApiError, errorMessage, register } from "@/lib/api";

// Same rules as the API (AccountsSetup.cs and AccountService.cs in Core), so we can warn before sending.
const MIN_PASSWORD_LENGTH = 10;
const MAX_NAME_LENGTH = 100;
const MAX_EMAIL_LENGTH = 256;

type Props = {
  lang: Locale;
  text: SignupTexts;
  initialCode: string; // from an invite link (/no/signup?code=...), or "" if typed by hand
};

/**
 * The sign-up form: invite code, name, email and password (twice). On success the API creates the
 * account and logs the user in, so we update the session and go straight to the search page.
 */
export function SignupForm({ lang, text, initialCode }: Props) {
  const router = useRouter();
  const { setMe } = useSession();

  const [inviteCode, setInviteCode] = useState(initialCode);
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [errors, setErrors] = useState<string[]>([]);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Next.js keeps this page alive (hidden) when you navigate away, and shows it again with all its state
  // (see web/CLAUDE.md). So empty the form just before it's hidden: no locked "Creating account…" button,
  // and no passwords left behind for the next person on the same computer.
  useLayoutEffect(() => {
    return () => {
      setInviteCode(initialCode);
      setName("");
      setEmail("");
      setPassword("");
      setConfirmPassword("");
      setErrors([]);
      setIsSubmitting(false);
    };
  }, [initialCode]);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault(); // stop the browser from reloading the page

    // Checks we can do here, before asking the API. The API checks everything again anyway.
    if (password !== confirmPassword) {
      setErrors([text.errors.passwordsDontMatch]);
      return;
    }
    if (password.length < MIN_PASSWORD_LENGTH) {
      setErrors([text.errors.passwordTooShort]);
      return;
    }

    setErrors([]);
    setIsSubmitting(true);
    try {
      const me = await register(inviteCode.trim(), email.trim(), name.trim(), password);
      setMe(me); // the new user is logged in: tell the menu
      router.push(`/${lang}/app/search`);
    } catch (e) {
      setErrors(signupErrorTexts(e, text));
      setIsSubmitting(false);
    }
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5">
      {errors.length > 0 && (
        <Alert variant="destructive">
          <AlertDescription>
            <ul className="grid gap-1">
              {errors.map((error) => (
                <li key={error}>{error}</li>
              ))}
            </ul>
          </AlertDescription>
        </Alert>
      )}

      <Field id="invite-code" label={text.inviteCode}>
        <Input
          id="invite-code"
          required
          autoComplete="off"
          placeholder="XXXX-XXXX-XXXX"
          value={inviteCode}
          onChange={(e) => setInviteCode(e.target.value)}
          disabled={isSubmitting}
        />
      </Field>

      <Field id="name" label={text.name}>
        <Input
          id="name"
          required
          maxLength={MAX_NAME_LENGTH}
          autoComplete="name"
          value={name}
          onChange={(e) => setName(e.target.value)}
          disabled={isSubmitting}
        />
      </Field>

      <Field id="email" label={text.email}>
        <Input
          id="email"
          type="email"
          required
          maxLength={MAX_EMAIL_LENGTH}
          autoComplete="email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          disabled={isSubmitting}
        />
      </Field>

      <Field id="password" label={text.password} hint={text.passwordHint}>
        {/* "new-password" tells the browser's password manager to suggest and save a new password. */}
        <Input
          id="password"
          type="password"
          required
          minLength={MIN_PASSWORD_LENGTH}
          autoComplete="new-password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          disabled={isSubmitting}
        />
      </Field>

      <Field id="confirm-password" label={text.confirmPassword}>
        <Input
          id="confirm-password"
          type="password"
          required
          autoComplete="new-password"
          value={confirmPassword}
          onChange={(e) => setConfirmPassword(e.target.value)}
          disabled={isSubmitting}
        />
      </Field>

      <Button type="submit" size="lg" className="h-10" disabled={isSubmitting}>
        {isSubmitting ? text.submitting : text.submit}
      </Button>

      <p className="text-sm text-muted-foreground">
        {text.haveAccount}{" "}
        <Link href={`/${lang}/login`} className="underline underline-offset-4">
          {text.loginLink}
        </Link>
      </p>
    </form>
  );
}

// A label, the input, and an optional hint under it.
function Field({ id, label, hint, children }: { id: string; label: string; hint?: string; children: ReactNode }) {
  return (
    <div className="grid gap-2">
      <Label htmlFor={id}>{label}</Label>
      {children}
      {hint && <p className="text-xs text-muted-foreground">{hint}</p>}
    </div>
  );
}

// Which API error codes mean which message. Identity can send two codes for one problem
// (e.g. DuplicateEmail and DuplicateUserName, since the email is also the user name).
const messageForCode: Record<string, keyof SignupTexts["errors"]> = {
  invalidInvite: "invalidInvite",
  inviteUsed: "inviteUsed",
  inviteExpired: "inviteExpired",
  nameRequired: "nameRequired",
  nameTooLong: "nameTooLong",
  emailTooLong: "emailTooLong",
  PasswordTooShort: "passwordTooShort",
  InvalidEmail: "invalidEmail",
  InvalidUserName: "invalidEmail",
  DuplicateEmail: "emailTaken",
  DuplicateUserName: "emailTaken",
};

// Turns a failed sign-up into messages for the user, without repeats.
function signupErrorTexts(error: unknown, text: SignupTexts): string[] {
  if (!(error instanceof ApiError)) {
    return [errorMessage(error)];
  }
  if (error.status === 429) {
    return [text.errors.tooManyAttempts]; // the rate limit (10 tries a minute)
  }
  if (error.codes.length === 0) {
    return [errorMessage(error)]; // e.g. "Couldn't reach the server"
  }

  const messages = error.codes.map((code) => text.errors[messageForCode[code] ?? "generic"]);
  return [...new Set(messages)]; // a Set keeps each message only once
}
