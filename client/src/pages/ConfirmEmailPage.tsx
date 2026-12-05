import { useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router";

import { confirmEmail } from "../api/authApi";
import mainLogo from "../assets/branding/main-logo.svg";
import "./LoginPage.css";

export default function ConfirmEmailPage() {
  const [searchParams] = useSearchParams();
  const userId = searchParams.get("userId");
  const token = searchParams.get("token");

  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isConfirmed, setIsConfirmed] = useState(false);
  const [errorMessage, setErrorMessage] = useState("");

  const hasValidParams = Boolean(userId && token);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!userId || !token || isSubmitting || isConfirmed) return;

    setIsSubmitting(true);
    setErrorMessage("");

    try {
      await confirmEmail(userId, token);
      setIsConfirmed(true);
    } catch (error) {
      setErrorMessage(
        error instanceof Error
          ? error.message
          : "Unable to confirm your email. Please try again.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main className="auth-page">
      <section className="auth-card" aria-labelledby="confirm-email-title">
        <div className="auth-brand-panel">
          <img
            className="auth-logo"
            src={mainLogo}
            alt="Knight School Inc."
          />
          <p className="auth-brand-message">
            Confirm your email to finish setting up your Knight School account.
          </p>
        </div>

        <div className="auth-form-panel">
          <p className="auth-eyebrow">Participant portal</p>

          <h1 className="auth-title" id="confirm-email-title">
            {isConfirmed ? "Email confirmed" : "Confirm your email"}
          </h1>

          {isConfirmed ? (
            <p className="auth-description" role="status">
              Your email address is confirmed. You can now sign in.
            </p>
          ) : !hasValidParams ? (
            <p className="auth-status" role="alert">
              This link is incomplete. Open the full link from your
              confirmation email.
            </p>
          ) : (
            <form className="auth-form" onSubmit={handleSubmit}>
              <p className="auth-description">
                Select Confirm email to finish setting up your account.
              </p>

              <button
                className="auth-submit"
                type="submit"
                disabled={isSubmitting}
              >
                {isSubmitting ? "Confirming…" : "Confirm email"}
              </button>

              {errorMessage && (
                <p className="auth-status" role="alert">
                  {errorMessage}
                </p>
              )}
            </form>
          )}

          {!isConfirmed && (
            <p className="auth-register">
              <Link to="/resend-confirmation">
                Request a new confirmation link
              </Link>
            </p>
          )}

          <p className="auth-register">
            <Link to="/login">
              {isConfirmed ? "Sign in" : "Back to sign in"}
            </Link>
          </p>
        </div>
      </section>
    </main>
  );
}