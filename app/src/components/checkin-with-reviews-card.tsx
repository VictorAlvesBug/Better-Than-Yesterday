import { CheckinEnriched, CheckinReview, CheckinStatus } from '@/types/checkin.type';
import { getColor } from '@/types/color.type';
import React, { useEffect, useMemo, useRef, useState } from 'react';
import { Modal, Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import createCheckinRepository from '../api/checkinRepository';
import Memory from '../api/memory';
import { formatRelativeDateTime } from '../utils/dateUtils';
import { formatIntegerCompact } from '../utils/numberUtils';
import EvidencePhoto from './evidence-photo';
import Icon from './icon';
import ProfilePhoto from './profile-photo';
import useNavigation from '../hooks/useNavigation';
import { Button } from './button';
import ModalCloseButton from './modal-close-button';
import { toastErrorMessage, toastSuccessMessage } from '../utils/toastUtils';

const REPLACE_LEAD_MS = 4 * 60 * 60 * 1000;

function canReplaceCheckIn(
  userId: string,
  checkinUserId: string,
  isReplacement: boolean,
  reviewClosesAt: string | null | undefined,
) {
  if (userId !== checkinUserId || isReplacement || !reviewClosesAt)
    return false;

  return new Date(reviewClosesAt).getTime() - Date.now() >= REPLACE_LEAD_MS;
}

type CheckinWithReviewsCardProps = {
  checkin: CheckinEnriched;
  onUpdate: (checkin: CheckinEnriched) => void;
  readOnly?: boolean;
}

export default function CheckinWithReviewsCard({ checkin, onUpdate, readOnly = false }: CheckinWithReviewsCardProps) {
  const { id, userName, userPhotoUrl, date, title, evidencePhotoUrl, status, reviews, userId: checkinUserId, isReplacement, reviewClosesAt, createdAt } = checkin;
  const navigation = useNavigation();

  const [userId, setUserId] = useState('');
  const [userReview, setUserReview] = useState<CheckinReview | undefined>();
  const [reportOpen, setReportOpen] = useState(false);
  const [reportReason, setReportReason] = useState('');
  const [pendingHintOpen, setPendingHintOpen] = useState(false);
  const [reviewing, setReviewing] = useState(false);
  const [hintAnchor, setHintAnchor] = useState({ x: 0, y: 0, height: 0 });
  const pendingBadgeRef = useRef<View>(null);

  const reviewDeadline = reviewClosesAt
    ? new Date(reviewClosesAt)
    : new Date(new Date(createdAt).getTime() + 24 * 60 * 60 * 1000);
  const pendingHint = `Recebendo avaliações até ${formatRelativeDateTime(reviewDeadline)}`;

  const openPendingHint = () => {
    pendingBadgeRef.current?.measureInWindow((x, y, _width, height) => {
      setHintAnchor({ x, y, height });
      setPendingHintOpen(true);
    });
  };

  useEffect(() => {
    const fetchUserId = async () => {
      const storedUserId = await Memory.get('userId') || '';
      setUserId(storedUserId);
    };
    fetchUserId();
  }, []);

  useEffect(() => {
    if (!userId) {
      setUserReview(undefined);
      return;
    }

    setUserReview(reviews.find(review => review.reviewerId === userId));
  }, [userId, reviews]);

  const checkinRepository = useMemo(() => createCheckinRepository(), []);

  const submitReview = async (status: 'Validated' | 'Rejected') => {
    if (reviewing || !userId)
      return;

    setReviewing(true);
    try {
      const review: CheckinReview = {
        reviewerId: userId,
        status,
      };
      const checkinUpdated = await checkinRepository.saveReview(id, review);
      setUserReview(review);
      onUpdate(checkinUpdated);
    } catch {
      toastErrorMessage('Não deu para enviar a avaliação');
    } finally {
      setReviewing(false);
    }
  };

  return (
    <View className="flex flex-col items-start justify-center w-full gap-2 pb-4 overflow-hidden bg-white shadow-md rounded-2xl">
      <EvidencePhoto uri={evidencePhotoUrl} />

      <View className="flex flex-row items-center justify-start w-full gap-1 px-4">
        <ProfilePhoto name={userName} photoUrl={userPhotoUrl} />
        <View className="flex flex-col items-start justify-center flex-1 px-4 py-2">
          <Text className="w-full text-base font-medium"
            numberOfLines={1}
            ellipsizeMode="tail"
          >
            {userName}
          </Text>
          <Text style={{ color: getColor("gray-3") }} className="text-xs" numberOfLines={1}>
            {formatRelativeDateTime(date)}
          </Text>
        </View>
        {status === 'Pending' ? (
          <View ref={pendingBadgeRef} collapsable={false}>
            <Pressable onPress={openPendingHint}>
              {renderStatus(status)}
            </Pressable>
          </View>
        ) : renderStatus(status)}
      </View>

      <Text className="px-6 text-md">{title}</Text>

      {userId && userId !== checkinUserId && !readOnly && (
        <View className="px-6 mt-3">
          <Button color="danger" type="outline" textSize="text-sm" className="h-10" action={() => setReportOpen(true)}>
            Denunciar
          </Button>
        </View>
      )}

      <Modal visible={reportOpen} transparent animationType="fade" onRequestClose={() => setReportOpen(false)}>
        <View style={{ flex: 1, backgroundColor: 'rgba(0,0,0,0.4)', justifyContent: 'center', paddingHorizontal: 24 }}>
          <View className="relative gap-3 p-4 bg-white rounded-3xl">
            <ModalCloseButton onPress={() => setReportOpen(false)} />
            <Text style={{ color: getColor('black') }} className="pr-8 text-lg font-bold">Denunciar check-in</Text>
            <TextInput
              value={reportReason}
              onChangeText={setReportReason}
              placeholder="Motivo"
              className="px-3 py-2 border border-gray-300 rounded-xl"
            />
            <Button action={async () => {
              const reason = reportReason.trim();
              if (!reason) {
                toastErrorMessage('Conta o motivo da denúncia');
                return;
              }

              try {
                await checkinRepository.report(id, userId, reason);
                toastSuccessMessage('Denúncia na mesa. O dono já fica sabendo');
                setReportOpen(false);
                setReportReason('');
              } catch {
                toastErrorMessage('A denúncia não entrou. Tenta de novo.');
              }
            }}>
              Enviar
            </Button>
          </View>
        </View>
      </Modal>
      <Modal visible={pendingHintOpen} transparent animationType="fade" onRequestClose={() => setPendingHintOpen(false)}>
        <View style={{ flex: 1 }}>
          <Pressable style={StyleSheet.absoluteFill} onPress={() => setPendingHintOpen(false)} />
          <View
            className="px-3 py-2 rounded-xl"
            style={{
              position: 'absolute',
              top: hintAnchor.y + hintAnchor.height + 8,
              left: Math.max(16, hintAnchor.x - 140),
              width: 220,
              backgroundColor: getColor('black'),
            }}
          >
            <Text style={{ color: getColor('white') }} className="text-xs">{pendingHint}</Text>
          </View>
        </View>
      </Modal>
      {!readOnly && canReplaceCheckIn(userId, checkinUserId, isReplacement, reviewClosesAt) && (
        <View className="gap-2 px-6 mt-3">
          {reviews.filter((review) => review.status === 'Rejected').length > Math.floor(reviews.length / 2) && (
            <Text style={{ color: getColor('dark-orange') }} className="text-sm">
              Este check-in está perdendo a votação. Vale trocar.
            </Text>
          )}
          <Button
            color={{ text: 'primary', border: 'primary', background: 'light-primary' }}
            textSize="text-sm"
            className="h-10 border-2"
            action={() => navigation.push(`/create-checkin?checkInId=${id}`)}
          >
            Trocar check-in
          </Button>
        </View>
      )}

      {(userId !== checkinUserId && (reviews.length > 0 || status === 'Pending'))
        && <View style={{ backgroundColor: getColor("gray-d"), width: "90%", height: 0.5 }} className="mx-auto mt-3 mb-1"></View>}

      {reviews.length > 0 && renderReviews(reviews)}

      {status === 'Pending' && userId !== checkinUserId && !readOnly && renderReviewSection(userReview, reviewing, submitReview)}
    </View>
  );
}

function renderStatus(status: CheckinStatus) {
  const defaultClasses = 'px-3 py-1 font-semibold rounded-full text-sm';

  if (status === 'Pending')
    return (
      <Text style={{ backgroundColor: getColor("light-warning"), color: getColor("dark-orange") }} className={`${defaultClasses}`}>
        Pendente
      </Text>
    );
  if (status === 'Validated')
    return (
      <Text style={{ backgroundColor: getColor("light-success"), color: getColor("success") }} className={`${defaultClasses}`}>
        Validado
      </Text>
    );
  if (status === 'Rejected')
    return (
      <Text style={{ backgroundColor: getColor("light-danger"), color: getColor("danger") }} className={`${defaultClasses}`}>
        Rejeitado
      </Text>
    );
}

function renderReviews(reviews: CheckinReview[]) {
  const validationReviews = reviews.filter(
    (review) => review.status === 'Validated',
  );
  const rejectionReviews = reviews.filter(
    (review) => review.status === 'Rejected',
  );

  const validationText =
    validationReviews.length === 1 ? 'validação' : 'validações';
  const rejectionText =
    rejectionReviews.length === 1 ? 'rejeição' : 'rejeições';

  return (
    <View className="flex flex-row items-center justify-start w-full gap-4 px-6">
      {validationReviews.length > 0 && (
        <View className="flex flex-row items-center justify-center gap-2">
          <Icon type="font-awesome-5" name="check-circle" size={14} color={"success"} />
          <Text style={{ color: getColor("success") }} className="font-bold">
            {formatIntegerCompact(validationReviews.length)} {validationText}
          </Text>
        </View>
      )}
      {rejectionReviews.length > 0 && (
        <View className="flex flex-row items-center justify-center gap-2">
          <Icon type="font-awesome-6" name="flag" size={14} color={"danger"} />
          <Text style={{ color: getColor("danger") }} className="font-bold">
            {formatIntegerCompact(rejectionReviews.length)} {rejectionText}
          </Text>
        </View>
      )}
    </View>
  );
}

function renderReviewSection(
  userReview: CheckinReview | undefined,
  reviewing: boolean,
  submitReview: (status: 'Validated' | 'Rejected') => Promise<void>,
) {
  if (userReview !== undefined) {
    const isValidated = userReview.status === 'Validated';
    return (
      <View className="flex flex-row items-center justify-center w-full gap-2 px-4 py-2">
        <Icon
          type="font-awesome-5"
          name={isValidated ? 'check-circle' : 'flag'}
          size={14}
          color={isValidated ? 'success' : 'danger'}
        />
        <Text
          style={{ color: getColor(isValidated ? 'success' : 'danger') }}
          className="font-bold"
        >
          {isValidated ? 'Você já validou este check-in' : 'Você já rejeitou este check-in'}
        </Text>
      </View>
    );
  }

  return (
    <View className="flex flex-row items-center justify-between w-full gap-2 px-4">
      <Pressable
        style={{ backgroundColor: getColor("light-success") }}
        onPress={() => submitReview('Validated')}
        disabled={reviewing}
        className={`flex-1 py-2 rounded-xl ${reviewing ? 'opacity-40' : ''}`}>
        <View className="flex flex-row items-center justify-center w-full gap-2">
          <Icon type="font-awesome-5" name="check-circle" size={14} color={"success"} />
          <Text style={{ color: getColor("success") }} className="font-bold">Validar</Text>
        </View>
      </Pressable>
      <Pressable
        style={{ backgroundColor: getColor("light-danger") }}
        onPress={() => submitReview('Rejected')}
        disabled={reviewing}
        className={`flex-1 px-4 py-2 rounded-xl ${reviewing ? 'opacity-40' : ''}`}>
        <View className="flex flex-row items-center justify-center w-full gap-2">
          <Icon type="font-awesome-6" name="flag" size={14} color={"danger"} />
          <Text style={{ color: getColor("danger") }} className="font-bold">Rejeitar</Text>
        </View>
      </Pressable>
    </View>
  );
}
