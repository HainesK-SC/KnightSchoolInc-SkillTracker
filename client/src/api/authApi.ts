import { apiRequest } from "./apiClient";

export type CurrentUser = {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  displayName: string;
  avatarImagePath: string | null;
  roles: string[];
};

export type LoginRequest = {
  email: string;
  password: string;
};

export type RegisterRequest = {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
};

export function loginUser(request: LoginRequest) {
  return apiRequest<CurrentUser>("/api/auth/login", {
    method: "POST",
    body: JSON.stringify(request),
  });
}

export function registerUser(request: RegisterRequest) {
  return apiRequest<{ message: string }>("/api/auth/register", {
    method: "POST",
    body: JSON.stringify(request),
  });
}

export function getCurrentUser() {
  return apiRequest<CurrentUser>("/api/auth/me");
}

export function logoutUser() {
  return apiRequest<void>("/api/auth/logout", {
    method: "POST",
  });
}

export function confirmEmail(appUserId: string, token: string) {
  return apiRequest<void>("/api/auth/confirm-email", {
    method: "POST",
    body: JSON.stringify({ appUserId, token }),
  });
}

export function requestPasswordReset(email: string) {
  return apiRequest<{ message: string }>("/api/auth/forgot-password", {
    method: "POST",
    body: JSON.stringify({ email }),
  });
}

export function resetPassword(request: {
  email: string;
  token: string;
  newPassword: string;
}) {
  return apiRequest<void>("/api/auth/reset-password", {
    method: "POST",
    body: JSON.stringify(request),
  });
}

export function resendConfirmation(email: string) {
  return apiRequest<{ message: string }>("/api/auth/resend-confirmation", {
    method: "POST",
    body: JSON.stringify({ email }),
  });
}