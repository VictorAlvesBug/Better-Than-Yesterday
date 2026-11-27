import { GoogleSignin } from '@react-native-google-signin/google-signin';
import Memory from '@/src/api/memory';

let refreshInFlight: Promise<string | null> | null = null;

export function refreshGoogleIdToken(): Promise<string | null> {
  if (!refreshInFlight)
    refreshInFlight = refreshOnce().finally(() => {
      refreshInFlight = null;
    });

  return refreshInFlight;
}

async function refreshOnce(): Promise<string | null> {
  try {
    const response = await GoogleSignin.signInSilently();
    if (response.type !== 'success' || !response.data.idToken)
      return null;

    await Memory.set('google_idToken', response.data.idToken);
    return response.data.idToken;
  } catch {
    return null;
  }
}
