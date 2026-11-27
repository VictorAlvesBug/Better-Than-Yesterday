import { getColor } from '@/types/color.type';
import { Href } from 'expo-router';
import { useState } from 'react';
import { ScrollView, Text, View } from 'react-native';
import { Button } from '../components/button';
import Icon from '../components/icon';
import JoinChallengeModal from '../components/join-challenge-modal';
import ScreenHeader from '../components/screen-header';
import ScreenLayout from '../components/screen-layout';
import SideDrawer, { SideDrawerOpenButton } from '../components/side-drawer';
import useNavigation from '../hooks/useNavigation';

function ActionLabel({
  icon,
  label,
  outline = false,
}: {
  icon: 'add-circle-outline' | 'ticket-outline' | 'flame-outline' | 'person-outline';
  label: string;
  outline?: boolean;
}) {
  return (
    <View className="items-center justify-center w-full h-full">
      <View className="absolute left-0 h-full justify-center">
        <Icon name={icon} size={20} color="gray-3" />
      </View>
      <Text
        style={{ color: getColor('gray-3') }}
        className={outline ? 'text-lg font-semibold' : 'text-lg font-bold'}
      >
        {label}
      </Text>
    </View>
  );
}

export default function ManageChallengesScreen() {
  const navigation = useNavigation();
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);
  const [isJoinModalOpen, setIsJoinModalOpen] = useState(false);

  return (
    <View className="flex-1">
      <ScreenLayout
        header={
          <ScreenHeader
            title="Desafios"
            left={<SideDrawerOpenButton setIsDrawerOpen={setIsDrawerOpen} />}
          />
        }
      >
        <JoinChallengeModal
          visible={isJoinModalOpen}
          onClose={() => setIsJoinModalOpen(false)}
        />
        <ScrollView
          showsVerticalScrollIndicator={false}
          contentContainerStyle={{ paddingBottom: 120 }}
        >
          <View className="w-full px-4 gap-3 py-3">
            <Button action={() => navigation.push('/create-challenge')}>
              <ActionLabel icon="add-circle-outline" label="Criar desafio" />
            </Button>
            <Button action={() => setIsJoinModalOpen(true)}>
              <ActionLabel icon="ticket-outline" label="Tenho um convite" />
            </Button>
            <Button action={() => navigation.push('/public-challenges')}>
              <ActionLabel icon="flame-outline" label="Desafios em alta" />
            </Button>
            <Button action={() => navigation.push('/my-challenges' as Href)} type="outline">
              <ActionLabel icon="person-outline" label="Meus desafios" outline />
            </Button>
          </View>
        </ScrollView>
      </ScreenLayout>
      <SideDrawer isOpen={isDrawerOpen} onClose={() => setIsDrawerOpen(false)} />
    </View>
  );
}
