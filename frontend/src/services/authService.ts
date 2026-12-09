import { api, http, refreshSession } from "./api";
import type { CurrentUser, LoginResponse } from "../types/auth";
import {
  clearTokens,
  getRefreshToken,
  setAccessToken,
  setRefreshToken,
} from "./tokenStore";

export async function login(
  email: string,
  password: string,
): Promise<LoginResponse> {
  const session = await http.post<LoginResponse>("/auth/login", {
    email,
    password,
  });
  setAccessToken(session.token);
  setRefreshToken(session.refreshToken);
  return session;
}

/** Restores a session from the stored refresh token, or returns null. */
export function restoreSession(): Promise<LoginResponse | null> {
  return refreshSession();
}

export async function logout(): Promise<void> {
  const refreshToken = getRefreshToken();
  try {
    if (refreshToken) await api.post("/auth/logout", { refreshToken });
  } catch {
    // The local session is cleared regardless of the server response.
  } finally {
    clearTokens();
  }
}

export function getCurrentUser(): Promise<CurrentUser> {
  return http.get<CurrentUser>("/me");
}

export type PublicAccountType = "Donor" | "Beneficiary";

/** Registers a Donor or Beneficiary account. The request body shape is unverified (no DTO in the upload). */
export function register(
  email: string,
  password: string,
  role: PublicAccountType,
): Promise<unknown> {
  return http.post("/auth/register", {
    email,
    password,
    accountType: role,
  });
}
