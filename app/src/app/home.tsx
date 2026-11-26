import Memory from '@/src/api/memory';
import createChallengeRepository from '@/src/api/challengeRepository';
import createUserRepository from '@/src/api/userRepository';
import { getColor } from '@/types/color.type';
import React, { useEffect, useMemo, useState } from 'react';
import { ActivityIndicator, Text, View } from 'react-native';
import NotFoundState from '../components/not-found-state';
import { useAuth } from '../context/auth';
import CreateUserScreen from './create-user';
import LoginScreen from './login';
import ManageChallengesScreen from './manage-challenges';
import NotFoundScreen from './not-found';
import ChallengeTrackerScreen from './challenge-tracker';

type RedirectionScreen = 'loading' | 'error' | 'not-found' | 'login' | 'create-user' | 'challenge-tracker' | 'manage-challenges';

export default function HomeScreen() {
    const { isReady, isSignedIn, authUser } = useAuth();
    const [redirectionScreen, setRedirectionScreen] = useState<RedirectionScreen>('loading');
    const [attempt, setAttempt] = useState(0);
    const userRepository = useMemo(() => createUserRepository(), []);
    const challengeRepository = useMemo(() => createChallengeRepository(), []);

    useEffect(() => {
        if (!isReady)
            return;

        if (!isSignedIn || !authUser) {
            setRedirectionScreen('login');
            return;
        }

        let cancelled = false;

        const fetchData = async () => {
            setRedirectionScreen('loading');

            try {
                const users = await userRepository.list({ email: authUser.email });
                if (cancelled)
                    return;

                const dbUser = users[0];
                if (!dbUser) {
                    setRedirectionScreen('create-user');
                    return;
                }

                await Memory.set('userId', dbUser.id);
                const lastAccessedChallengeId = await Memory.get('challengeId');
                if (lastAccessedChallengeId) {
                    if (!cancelled)
                        setRedirectionScreen('challenge-tracker');
                    return;
                }

                const challenges = await challengeRepository.listByUserId(dbUser.id);
                if (cancelled)
                    return;

                if (challenges.length === 0) {
                    setRedirectionScreen('manage-challenges');
                    return;
                }

                await Memory.set('challengeId', challenges[0].id);

                if (!cancelled)
                    setRedirectionScreen('challenge-tracker');
            } catch {
                if (!cancelled)
                    setRedirectionScreen('error');
            }
        };

        fetchData();

        return () => {
            cancelled = true;
        };
    }, [isReady, isSignedIn, authUser, attempt, userRepository, challengeRepository]);

    switch (redirectionScreen) {
        case 'loading':
            return <View className="items-center justify-center flex-1" style={{ backgroundColor: getColor('gray-e') }}>
                <ActivityIndicator size="large" color={getColor("gray-6")} />
                {isSignedIn ? (
                    <Text style={{ color: getColor('gray-6') }} className="mt-2 text-sm">Abrindo a arena...</Text>
                ) : null}
            </View>
        case 'error':
            return <View className="flex-1 bg-white">
                <NotFoundState
                    title="Não deu para entrar"
                    description="A conexão falhou. Tenta de novo."
                    primaryLabel="Tentar de novo"
                    onPrimary={() => setAttempt(current => current + 1)}
                />
            </View>
        case 'login':
            return <LoginScreen />;
        case 'create-user':
            return <CreateUserScreen />;
        case 'challenge-tracker':
            return <ChallengeTrackerScreen />;
        case 'manage-challenges':
            return <ManageChallengesScreen />;
        case 'not-found':
        default:
            return <NotFoundScreen />;
    }
}
