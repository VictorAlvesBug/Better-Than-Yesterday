import { getColor } from '@/types/color.type';
import * as Haptics from 'expo-haptics';
import React, { useState } from 'react';
import { ActivityIndicator, ScrollView, Text, View } from 'react-native';
import { Button } from '../components/button';
import Card from '../components/card';
import NotFoundState from '../components/not-found-state';
import ScreenHeader from '../components/screen-header';
import ScreenLayout from '../components/screen-layout';
import { useAuth } from '../context/auth';
import useNavigation from '../hooks/useNavigation';
import { useRepositories } from '../hooks/useRepositories';
import { isPlatformAdmin } from '../utils/platformAdmin';
import { apiErrorMessage, isForbiddenError } from '../utils/apiErrorUtils';
import { toastErrorMessage, toastSuccessMessage } from '../utils/toastUtils';

const MOVES = [
  { days: -5, label: '⏮️ 5 dias' },
  { days: -1, label: '⏪ 1 dia' },
  { days: 1, label: '⏩ 1 dia' },
  { days: 5, label: '⏭️ 5 dias' },
] as const;

function moveErrorMessage(error: unknown): string {
  if (!(error instanceof Error))
    return 'Não deu para passar os dias';
  if (error.message.includes('StatusCode: 404'))
    return 'Passar os dias fica no ambiente de desenvolvimento';
  if (isForbiddenError(error))
    return apiErrorMessage(error, 'Só a conta da arena pode passar os dias');
  return error.message;
}

export default function AdminTimeScreen() {
  const navigation = useNavigation();
  const { authUser } = useAuth();
  const { admin } = useRepositories();
  const [saving, setSaving] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  if (!isPlatformAdmin(authUser?.email)) {
    return (
      <ScreenLayout header={<ScreenHeader title="Passar os dias" />}>
        <NotFoundState
          title="Nada para ver por aqui"
          description="Essa área fica com a conta da arena."
          primaryLabel="Voltar"
          onPrimary={() => navigation.back()}
        />
      </ScreenLayout>
    );
  }

  const move = async (days: number) => {
    try {
      setSaving(true);
      setErrorMessage(null);
      const message = await admin.moveInTime(days);
      await Haptics.notificationAsync(Haptics.NotificationFeedbackType.Success);
      toastSuccessMessage(message);
    } catch (error) {
      const message = moveErrorMessage(error);
      setErrorMessage(message);
      toastErrorMessage(message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <ScreenLayout header={<ScreenHeader title="Passar os dias" />}>
      <ScrollView className="flex-1 px-4 py-4">
        <Card className="mb-4">
          <Text style={{ color: getColor('gray-3') }} className="text-base leading-6">
            Cada toque move todos os desafios, check-ins e multas. Avançar faz o hoje virar o dia seguinte.
          </Text>
        </Card>

        {errorMessage ? (
          <Text style={{ color: getColor('danger') }} className="mb-4 text-sm">
            {errorMessage}
          </Text>
        ) : null}

        {saving ? (
          <View className="items-center py-4">
            <ActivityIndicator size="large" color={getColor('gray-6')} />
          </View>
        ) : (
          <View className="gap-3">
            {MOVES.map((step) => (
              <Button
                key={step.days}
                type={step.days < 0 ? 'outline' : 'default'}
                action={() => move(step.days)}
              >
                {step.label}
              </Button>
            ))}
          </View>
        )}
      </ScrollView>
    </ScreenLayout>
  );
}
