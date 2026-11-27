export function shouldRetryWithFreshToken(status: number | undefined, alreadyRetried: boolean): boolean {
  return status === 401 && !alreadyRetried;
}
