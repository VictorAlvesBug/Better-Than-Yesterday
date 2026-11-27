const PLATFORM_ADMIN_EMAIL = 'victoralvesbug@gmail.com';

export function isPlatformAdmin(email: string | null | undefined): boolean {
  return email?.trim().toLowerCase() === PLATFORM_ADMIN_EMAIL;
}
