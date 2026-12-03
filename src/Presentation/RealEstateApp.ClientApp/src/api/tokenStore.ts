let inMemoryAccessToken: string | null = null;

export function getAccessToken(): string | null {
  return inMemoryAccessToken;
}

export function setAccessToken(token: string | null): void {
  inMemoryAccessToken = token && token.trim().length > 0 ? token : null;
}

export function clearAccessToken(): void {
  inMemoryAccessToken = null;
}
