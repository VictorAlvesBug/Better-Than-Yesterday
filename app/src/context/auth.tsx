
import { type AuthUser } from "@/types/user.type";
import { GoogleSignin, isErrorWithCode, isSuccessResponse, statusCodes } from "@react-native-google-signin/google-signin";

import Memory from '@/src/api/memory';
import * as React from 'react';
import useNavigation from "../hooks/useNavigation";
import { toastErrorMessage, toastInfoMessage } from "../utils/toastUtils";

const AuthContext = React.createContext({
  isReady: false,
  isSignedIn: false,
  signIn: () => { },
  signOut: () => { },
  authUser: null as AuthUser | null,
  isLoading: false,
  errorMessage: null as string | null,
});

export const AuthProvider = ({ children }: { children: React.ReactNode }) => {
  const navigation = useNavigation();  

  const [isReady, setIsReady] = React.useState(false);
  const [isLoading, setIsLoading] = React.useState<boolean>(false);
  const [isSignedIn, setIsSignedIn] = React.useState<boolean>(false);
  const [errorMessage, setErrorMessage] = React.useState<string | null>(null);
  const [authUser, setAuthUser] = React.useState<AuthUser | null>(null);
  const ignoreRestore = React.useRef(false);

  React.useEffect(() => {
    const webClientId = process.env.EXPO_PUBLIC_GOOGLE_WEB_CLIENT_ID;
    GoogleSignin.configure({
      iosClientId: "533746197195-ifbe3ddgp75jf8cn6j3p2s10furm8tec.apps.googleusercontent.com",
      webClientId: webClientId || undefined,
      profileImageSize: 150,
    })

    let active = true;

    Memory.get("google_user")
      .then(storedUser => {
        if (!active || ignoreRestore.current || !storedUser)
          return;

        setAuthUser(storedUser);
        setIsSignedIn(true);
      })
      .finally(() => {
        if (active)
          setIsReady(true);
      });

    return () => {
      active = false;
    };
  }, []);

  const signIn = async () => {
    try {
      setIsLoading(true);

      await GoogleSignin.hasPlayServices();
      const response = await GoogleSignin.signIn();
      const success = isSuccessResponse(response);
      if (success) {
        const { idToken, user } = response.data;
        ignoreRestore.current = true;
        if (idToken)
          await Memory.set("google_idToken", idToken);
        setAuthUser(user);
        await Memory.set("google_user", user);
        setIsSignedIn(true);
        navigation.replace('/home');
      }
      else {
        setErrorMessage('Login com Google foi cancelado');
      }

      setIsLoading(false);
    } catch (error) {
      if (isErrorWithCode(error)) {
        switch (error.code) {
          case statusCodes.IN_PROGRESS:
            toastInfoMessage("Login com Google está em progresso");
            break;

          case statusCodes.PLAY_SERVICES_NOT_AVAILABLE:
            setErrorMessage("Play Services não está disponível");
            break;

          default:
            setErrorMessage(`${error.code}: ${error.message}`);
        }
      }
      else {
        setErrorMessage("Ops, ocorreu um erro");
      }

      setIsLoading(false);
    }
  }


  const signOut = async () => {
    ignoreRestore.current = true;

    try {
      await GoogleSignin.signOut();
    }
    catch (error) {
      toastErrorMessage(String(error));
    }

    await Memory.remove('google_idToken');
    await Memory.remove('google_user');
    await Memory.remove('userId');
    await Memory.remove('challengeId');
    setAuthUser(null);
    setIsSignedIn(false);
    navigation.replace('/login');
  }

  return (
    <AuthContext.Provider
      value={{
        authUser,
        isReady,
        isSignedIn,
        signIn,
        signOut,
        isLoading,
        errorMessage,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => {
  const context = React.useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};
