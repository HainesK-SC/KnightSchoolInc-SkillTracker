import { useState, type FormEvent } from "react";
import { Link } from "react-router";

import { ApiError } from "../api/apiClient";
import { requestPasswordReset } from "../api/authApi";
import mainLogo from "../assets/branding/main-logo.svg";
import "./LoginPage.css";

export default function ForgotPasswordPage() {
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isComplete, setIsComplete] = useState(false);
  const [errorMessage, setErrorMessage] = useState("");

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (isSubmitting || isComplete) return;

    const form = new FormData(event.currentTarget);
    const email = String(form.get("email") ?? "").trim();
    if (!email) return;

    setErrorMessage("");
    setIsSubmitting(true);

    try {
      await requestPasswordReset(email);
      setIsComplete(true);
    } catch (error) {
      if (error instanceof ApiError && error.status === 429) {
        setErrorMessage("Too many attempts. Please wait and try again later.");
      } else if (error instanceof ApiError && error.status === 0) {
        setErrorMessage("Unable to connect. Please try again.");
      } else {
        setErrorMessage("Could not submit the request. Please try again.");
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main className="auth-page">
      <section className="auth-card" aria-labelledby="forgot-password-title">
        <div className="auth-brand-panel">
          <img
            className="auth-logo"
            src={mainLogo}
            alt="Knight School Inc."
          />
          <p className="auth-brand-message">
            Get back into your Knight School account.
          </p>
        </div>

        <div className="auth-form-panel">
          <p className="auth-eyebrow">Participant portal</p>
          <h1 className="auth-title" id="forgot-password-title">
            {isComplete ? "Check your email" : "Forgot password?"}
          </h1>

          {isComplete ? (
            <p className="auth-description" role="status">
              If an account exists for that email, we’ll send a link to set
              your password.
            </p>
          ) : (
            <form className="auth-form" onSubmit={handleSubmit}>
              <p className="auth-description">
                Enter the email address you use for Knight School.
              </p>

              <div className="form-group">
                <label className="form-label" htmlFor="reset-email">
                  Email address
                </label>
                <input
                  className="form-input"
                  id="reset-email"
                  name="email"
                  type="email"
                  autoComplete="email"
                  maxLength={256}
                  disabled={isSubmitting}
                  required
                />
              </div>

              <button
                className="auth-submit"
                type="submit"
                disabled={isSubmitting}
              >
                {isSubmitting ? "Sending…" : "Send reset link"}
              </button>

              {errorMessage && (
                <p className="auth-status" role="alert">
                  {errorMessage}
                </p>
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