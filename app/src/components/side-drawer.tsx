import Memory from '@/src/api/memory';
import { getColor } from '@/types/color.type';
import { ChallengeEnriched } from '@/types/challenge.type';
import { User } from '@/types/user.type';
import { Href } from 'expo-router';
import React, { useEffect, useRef, useState } from 'react';
import {
  ActivityIndicator,
  Animated,
  Dimensions,
  Easing,
  Image,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { SafeAreaView, useSafeAreaInsets } from 'react-native-safe-area-context';
import { useAuth } from '../context/auth';
import useNavigation from '../hooks/useNavigation';
import { useRepositories } from '../hooks/useRepositories';
import { formatInteger, formatMoney } from '../utils/numberUtils';
import { isPlatformAdmin } from '../utils/platformAdmin';
import { toastErrorMessage } from '../utils/toastUtils';
import GradientView from './gradient-view';
import Icon from './icon';

const DRAWER_WIDTH = Dimensions.get('window').width * 0.8;
const ANIMATION_DURATION = 280;

type TextBalanceProps = {
  balance: number;
};

function TextBalanceForFinishedChallenge({ balance }: TextBalanceProps) {
  const isPositive = balance >= 0;

  const signal = isPositive ? '+' : '-';

  const formattedBalance = `${signal}${formatMoney(Math.abs(balance))}`;
  return (
    <Text
      style={{ color: getColor(isPositive ? 'lime' : 'danger') }}
      className="font-semibold"
    >
      {formattedBalance}
    </Text>
  );
}

type SideDrawerProps = {
  isOpen: boolean;
  onClose: () => void;
};

export default function SideDrawer({ isOpen, onClose }: SideDrawerProps) {
  const insets = useSafeAreaInsets();
  const { signOut, authUser } = useAuth();
  const navigation = useNavigation();
  const { challenge: challengeRepository, ranking: rankingRepository, user: userRepository } = useRepositories();

  const [loading, setLoading] = useState(true);
  const [user, setUser] = useState<User | null>(null);
  const [challenges, setChallenges] = useState<ChallengeEnriched[]>([]);
  const [rankingPosition, setRankingPosition] = useState<number | null>(null);
  const [mounted, setMounted] = useState(false);
  const mountedRef = useRef(false);

  const translateX = useRef(new Animated.Value(-DRAWER_WIDTH)).current;
  const overlayOpacity = useRef(new Animated.Value(0)).current;

  const activeChallenges = challenges.filter(challenge => challenge.status === 'NotStarted' || challenge.status === 'Running');
  const finishedChallenges = challenges.filter(challenge => challenge.status === 'Finished');

  useEffect(() => {
    if (isOpen) {
      mountedRef.current = true;
      setMounted(true);
      translateX.setValue(-DRAWER_WIDTH);
      overlayOpacity.setValue(0);
      Animated.parallel([
        Animated.timing(translateX, {
          toValue: 0,
          duration: ANIMATION_DURATION,
          easing: Easing.out(Easing.cubic),
          useNativeDriver: true,
        }),
        Animated.timing(overlayOpacity, {
          toValue: 0.4,
          duration: ANIMATION_DURATION,
          easing: Easing.out(Easing.cubic),
          useNativeDriver: true,
        }),
      ]).start();
      return;
    }

    if (!mountedRef.current)
      return;

    Animated.parallel([
      Animated.timing(translateX, {
        toValue: -DRAWER_WIDTH,
        duration: ANIMATION_DURATION,
        easing: Easing.in(Easing.cubic),
        useNativeDriver: true,
      }),
      Animated.timing(overlayOpacity, {
        toValue: 0,
        duration: ANIMATION_DURATION,
        easing: Easing.in(Easing.cubic),
        useNativeDriver: true,
      }),
    ]).start(({ finished }) => {
      if (!finished)
        return;
      mountedRef.current = false;
      setMounted(false);
    });
  }, [isOpen, overlayOpacity, translateX]);

  useEffect(() => {
    if (!isOpen)
      return;

    const fetchUser = async () => {
      try {
        const userId = await Memory.get('userId') || '';
        if (!userId) {
          navigation.replace('/login');
          return;
        }

        const dbUser = await userRepository.getById(userId);
        setUser(dbUser);
      } catch {
        toastErrorMessage('Não deu para carregar o seu perfil');
      }
    };

    fetchUser();
  }, [navigation, userRepository, isOpen]);

  useEffect(() => {
    if (!isOpen || !user)
      return;

    setLoading(true);

    const fetchChallenges = async () => {
      try {
        const userChallenges = await challengeRepository.listByUserId(user.id);
        setChallenges(userChallenges);

        const challengeId = await Memory.get('challengeId');
        if (challengeId) {
          try {
            const ranking = await rankingRepository.getByChallengeIdAndUserId(challengeId, user.id);
            setRankingPosition(ranking.currentUser.position);
          } catch {
            setRankingPosition(null);
          }
        } else {
          setRankingPosition(null);
        }
      } catch {
        toastErrorMessage('Não deu para carregar os seus desafios');
      } finally {
        setLoading(false);
      }
    };

    fetchChallenges();
  }, [challengeRepository, rankingRepository, user, isOpen]);

  if (!mounted)
    return null;

  return (
    <View
      style={[StyleSheet.absoluteFill, { zIndex: 30 }]}
      className="flex flex-row"
      pointerEvents={isOpen ? 'auto' : 'none'}
    >
      <Animated.View
        style={{
          width: DRAWER_WIDTH,
          alignSelf: 'stretch',
          transform: [{ translateX }],
        }}
      >
        <View style={{ flex: 1, backgroundColor: getColor('white') }}>
        <SafeAreaView edges={['top']} style={{ flex: 1 }}>
        <GradientView
          className="flex flex-row items-center justify-between gap-3 px-6 pt-6 pb-10"
        >
          {user ? (
            <Pressable
              className="flex flex-row items-center justify-between flex-1 gap-3"
              onPress={() => {
                navigation.push('/settings');
                onClose();
              }}
            >
              <Image
                source={{ uri: user.photoUrl || undefined }}
                resizeMode="cover"
                className="w-12 h-12 rounded-full"
                style={{ backgroundColor: getColor('gray-d') }}
              />
              <View className="flex flex-col items-start justify-center flex-1">
                <Text className="font-semibold text-white">{user.nickname}</Text>
                <Text className="font-thin text-white">
                  {rankingPosition
                    ? `Ranking: #${formatInteger(rankingPosition)}`
                    : 'Ranking: —'}
                </Text>
              </View>
            </Pressable>
          ) : (
            <View className="flex-1">
              <ActivityIndicator color={getColor('white')} />
            </View>
          )}
          <Pressable
            className="flex flex-row items-center justify-center w-10 h-10"
            onPress={onClose}
          >
            <Icon name="close" size={26} color="white" />
          </Pressable>
        </GradientView>
        <ScrollView
          className="flex-1"
          showsVerticalScrollIndicator={false}
          contentContainerStyle={{ paddingBottom: insets.bottom + 16 }}
        >
        <View className="flex flex-col">
          {loading && (
            <ActivityIndicator size="large" color={getColor('gray-6')} />
          )}
          {!loading && activeChallenges.length > 0 && (
            <View className="flex flex-col">
              <Text
                style={{ color: getColor('gray-3') }}
                className="px-6 pt-4 pb-2 text-xs font-semibold uppercase"
              >
                Desafios em jogo
              </Text>
              {activeChallenges.map(challenge => (
                <Pressable
                  key={challenge.id}
                  className="flex flex-row items-center justify-start gap-3 px-8 py-4"
                  onPress={async () => {
                    const forceReload = (await Memory.get('challengeId')) !== challenge.id;
                    await Memory.set('challengeId', challenge.id);
                    navigation.push('/challenge-tracker', forceReload);
                    onClose();
                  }}
                >
                  <View
                    style={{ backgroundColor: getColor('lime') }}
                    className="w-2 h-2 rounded-full"
                  />
                  <Text style={{ color: getColor('gray-3') }} className="flex-1 font-semibold" numberOfLines={1}>
                    {challenge.description ?? challenge.habitName}
                  </Text>
                  <Text
                    style={{ color: getColor((challenge.amountOwed ?? 0) > 0 ? 'danger' : 'success') }}
                    className="font-semibold"
                  >
                    {(challenge.amountOwed ?? 0) > 0
                      ? `-${formatMoney(challenge.amountOwed ?? 0)}`
                      : `+${formatMoney(challenge.rewardPool ?? 0)}`}
                  </Text>
                </Pressable>
              ))}
            </View>
          )}
          {!loading && finishedChallenges.length > 0 && (
            <View className="flex flex-col">
              <Text
                style={{ color: getColor('gray-3') }}
                className="px-6 pt-4 pb-2 text-xs font-semibold uppercase"
              >
                Desafios concluídos
              </Text>
              {finishedChallenges.map((challenge: ChallengeEnriched) => (
                <View
                  key={challenge.id}
                  className="flex flex-row items-center justify-between gap-3 px-8 py-4"
                >
                  <Text style={{ color: getColor('gray-3') }} className="font-semibold">
                    {challenge.description ?? challenge.habitName}
                  </Text>
                  <TextBalanceForFinishedChallenge balance={challenge.rewardPool ?? 0} />
                </View>
              ))}
            </View>
          )}
          {!loading && challenges.length > 0 && (
            <View
              style={{ backgroundColor: getColor('gray-9'), width: '90%', height: 0.5 }}
              className="mx-auto my-6"
            />
          )}
          <Pressable
            onPress={() => {
              navigation.replace('/manage-challenges');
              onClose();
            }}
            className="flex flex-row items-center justify-start gap-3 px-8 py-3"
          >
            <View className="flex flex-row items-center justify-center w-5">
              <Icon name="trophy-outline" size={16} color="gray-3" />
            </View>
            <Text style={{ color: getColor('gray-3') }} className="font-semibold">
              Desafios
            </Text>
          </Pressable>
          <Pressable
            onPress={() => {
              navigation.push('/notifications' as Href);
              onClose();
            }}
            className="flex flex-row items-center justify-start gap-3 px-8 py-3"
          >
            <View className="flex flex-row items-center justify-center w-5">
              <Icon name="notifications-outline" size={16} color="gray-3" />
            </View>
            <Text style={{ color: getColor('gray-3') }} className="font-semibold">
              Avisos
            </Text>
          </Pressable>
          {isPlatformAdmin(authUser?.email) && (
            <Pressable
              onPress={() => {
                navigation.push('/admin-time');
                onClose();
              }}
              className="flex flex-row items-center justify-start gap-3 px-8 py-3"
            >
              <View className="flex flex-row items-center justify-center w-5">
                <Icon name="time-outline" size={16} color="gray-3" />
              </View>
              <Text style={{ color: getColor('gray-3') }} className="font-semibold">
                Passar os dias
              </Text>
            </Pressable>
          )}
          <Pressable
            onPress={() => {
              navigation.push('/settings');
              onClose();
            }}
            className="flex flex-row items-center justify-start gap-3 px-8 py-3"
          >
            <View className="flex flex-row items-center justify-center w-5">
              <Icon name="settings-outline" size={16} color="gray-3" />
            </View>
            <Text style={{ color: getColor('gray-3') }} className="my-auto font-semibold">
              Configurações
            </Text>
          </Pressable>
          <Pressable
            onPress={() => {
              navigation.push('/about');
              onClose();
            }}
            className="flex flex-row items-center justify-start gap-3 px-8 py-3"
          >
            <View className="flex flex-row items-center justify-center w-5">
              <Icon name="information-circle-outline" size={16} color="gray-3" />
            </View>
            <Text style={{ color: getColor('gray-3') }} className="font-semibold">
              Sobre nós
            </Text>
          </Pressable>
          <Pressable
            onPress={signOut}
            className="flex flex-row items-center justify-start gap-3 px-8 py-3 mt-4"
          >
            <View className="flex flex-row items-center justify-center w-5">
              <Icon name="log-out-outline" size={16} color="danger" />
            </View>
            <Text style={{ color: getColor('danger') }} className="font-semibold">
              Sair
            </Text>
          </Pressable>
        </View>
        </ScrollView>
        </SafeAreaView>
        </View>
      </Animated.View>
      <Animated.View
        style={{
          flex: 1,
          backgroundColor: 'black',
          opacity: overlayOpacity,
          width: '100%',
        }}
      >
        <Pressable className="flex-1" onPress={onClose} />
      </Animated.View>
    </View>
  );
}

type SideDrawerOpenButtonProps = {
  setIsDrawerOpen: (open: boolean) => void;
};

export function SideDrawerOpenButton({ setIsDrawerOpen }: SideDrawerOpenButtonProps) {
  return (
    <Pressable
      className="flex items-center justify-center w-20 h-20"
      onPress={() => setIsDrawerOpen(true)}
      hitSlop={10}
    >
      <Icon name="menu" size={24} color="white" />
    </Pressable>
  );
}
