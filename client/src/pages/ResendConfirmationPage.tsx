import { useState, type FormEvent } from "react";
import { Link } from "react-router";

import { ApiError } from "../api/apiClient";
import { resendConfirmation } from "../api/authApi";
import mainLogo from "../assets/branding/main-logo.svg";
import "./LoginPage.css";

export default function ResendConfirmationPage() {
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isComplete, setIsComplete] = useState(false);
  const [errorMessage, setErrorMessage] = useState("");

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (isSubmitting || isComplete) return;

    const form = new FormData(event.currentTarget);
    const email = String(form.get("email") ?? "").trim();
    if (!email) return;

    setIsSubmitting(true);
    setErrorMessage("");

    try {
      await resendConfirmation(email);
      setIsComplete(true);
    } catch (error) {
      setErrorMessage(
        error instanceof ApiError && error.status === 429
          ? "Too many attempts. Please wait and try again later."
          : "Could not submit the request. Please try again.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main className="auth-page">
      <section className="auth-card" aria-labelledby="resend-title">
        <div className="auth-brand-panel">
          <img
            className="auth-logo"
            src={mainLogo}
            alt="Knight School Inc."
          />
          <p className="auth-brand-message">
            Confirm your email to finish setting up your account.
          </p>
        </div>

        <div className="auth-form-panel">
          <p className="auth-eyebrow">Participant portal</p>
          <h1 className="auth-title" id="resend-title">
            {isComplete ? "Check your email" : "Resend confirmation"}
          </h1>

          {isComplete ? (
            <p className="auth-description" role="status">
              If an account for that email still needs confirmation, we’ll
              send a new link.
            </p>
          ) : (
            <form className="auth-form" onSubmit={handleSubmit}>
              <div className="form-group">
                <label className="form-label" htmlFor="resend-email">
                  Email address
                </label>
                <input
                  className="form-input"
                  id="resend-email"
                  name="email"
                  type="email"
                  autoComplete="email"
                  maxLength={256}
                  required
                  disabled={isSubmitting}
                />
              </div>

              <button
                className="auth-submit"
                type="submit"
                disabled={isSubmitting}
              >
                {isSubmitting ? "Sending…" : "Send confirmation email"}
              </button>

              {errorMessage && (
                <p className="auth-status" role="alert">{errorMessage}</p>
              )}
            </form>
          )}

          <p className="auth-register">
            <Link to="/login">Back to sign in</Link>
          </p>
        </div>
      </section>
    </main>
  );
}