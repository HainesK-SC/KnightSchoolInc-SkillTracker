import { useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router";

import { resetPassword } from "../api/authApi";
import mainLogo from "../assets/branding/main-logo.svg";
import "./LoginPage.css";

export default function ResetPasswordPage() {
  const [searchParams] = useSearchParams();
  const email = searchParams.get("email");
  const token = searchParams.get("token");

  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isComplete, setIsComplete] = useState(false);
  const [errorMessage, setErrorMessage] = useState("");

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!email || !token || isSubmitting || isComplete) return;

    const form = new FormData(event.currentTarget);
    const newPassword = String(form.get("newPassword") ?? "");
    const confirmPassword = String(form.get("confirmPassword") ?? "");

    setErrorMessage("");

    if (newPassword !== confirmPassword) {
      setErrorMessage("The passwords do not match.");
      return;
    }

    setIsSubmitting(true);

    try {
      await resetPassword({ email, token, newPassword });
      setIsComplete(true);
    } catch (error) {
      setErrorMessage(
        error instanceof Error
          ? error.message
          : "Could not set your password. Please try again.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main className="auth-page">
      <section className="auth-card" aria-labelledby="reset-password-title">
        <div className="auth-brand-panel">
          <img
            className="auth-logo"
            src={mainLogo}
            alt="Knight School Inc."
          />
          <p className="auth-brand-message">
            Set a password for your Knight School account.
          </p>
        </div>

        <div className="auth-form-panel">
          <p className="auth-eyebrow">Participant portal</p>
          <h1 className="auth-title" id="reset-password-title">
            {isComplete ? "Password set" : "Set your password"}
          </h1>

          {isComplete ? (
            <p className="auth-description" role="status">
              You can now sign in with your new password.
            </p>
          ) : !email || !token ? (
            <p className="auth-status" role="alert">
              This link is incomplete. Open the full link from your email or{" "}
              <Link to="/forgot-password">request a new one</Link>.
            </p>
          ) : (
            <form className="auth-form" onSubmit={handleSubmit}>
              <p className="auth-description">
                Use at least 8 characters with an uppercase letter, a lowercase
                letter, a number, and a symbol.
              </p>

              <div className="form-group">
                <label className="form-label" htmlFor="new-password">
                  New password
                </label>
                <input
                  className="form-input"
                  id="new-password"
                  name="newPassword"
                  type="password"
                  autoComplete="new-password"
                  minLength={8}
                  disabled={isSubmitting}
                  required
                />
              </div>

              <div className="form-group">
                <label className="form-label" htmlFor="confirm-new-password">
                  Confirm new password
                </label>
                <input
                  className="form-input"
                  id="confirm-new-password"
                  name="confirmPassword"
                  type="password"
                  autoComplete="new-password"
                  minLength={8}
                  disabled={isSubmitting}
                  required
                />
              </div>

              <button
                className="auth-submit"
                type="submit"
                disabled={isSubmitting}
              >
                {isSubmitting ? "Saving…" : "Save password"}
              </button>

              {errorMessage && (
                <p className="auth-status" role="alert">{errorMessage}</p>
              )}

              <p className="auth-register">
                Link expired?{" "}
                <Link to="/forgot-password">Request a new link</Link>
              </p>
            </form>
          )}

          <p className="auth-register">
            <Link to="/login">{isComplete ? "Sign in" : "Back to sign in"}</Link>
          </p>
        </div>
      </section>
    </main>
  );
}