import { PixCharge } from '@/types/penalty.type';
import { getColor } from '@/types/color.type';
import Clipboard from '@react-native-clipboard/clipboard';
import * as Haptics from 'expo-haptics';
import React, { useCallback, useEffect, useState } from 'react';
import { ActivityIndicator, Image, Text, View } from 'react-native';
import { useRepositories } from '../hooks/useRepositories';
import { getDateTimeToFront } from '../utils/dateUtils';
import { formatMoney, getDigits } from '../utils/numberUtils';
import { toastSuccessMessage } from '../utils/toastUtils';
import { Button } from './button';
import Card from './card';
import Input from './input';

type PixPaymentCardProps = {
  challengeId: string;
  penaltyId: string;
};

type PixStep =
  | { kind: 'loading' }
  | { kind: 'needs-cpf'; message: string }
  | { kind: 'error'; message: string }
  | { kind: 'ready'; charge: PixCharge };

const CPF_LENGTH = 11;
const FALLBACK_ERROR = 'Não deu para gerar o Pix agora.';

export default function PixPaymentCard({ challengeId, penaltyId }: PixPaymentCardProps) {
  const { penalty: penaltyRepository } = useRepositories();
  const [step, setStep] = useState<PixStep>({ kind: 'loading' });
  const [cpf, setCpf] = useState('');

  const requestCharge = useCallback(async (taxId?: string) => {
    setStep({ kind: 'loading' });
    try {
      const charge = await penaltyRepository.createPixCharge(challengeId, penaltyId, taxId);
      setStep({ kind: 'ready', charge });
      await Haptics.notificationAsync(Haptics.NotificationFeedbackType.Success);
    } catch (error) {
      const message = getRejectionReason(error);
      setStep(isCpfRejection(message) ? { kind: 'needs-cpf', message } : { kind: 'error', message });
    }
  }, [challengeId, penaltyId, penaltyRepository]);

  useEffect(() => {
    requestCharge();
  }, [requestCharge]);

  if (step.kind === 'loading')
    return (
      <Card className="items-center w-full gap-2">
        <ActivityIndicator size="small" color={getColor('violet')} />
        <Text style={{ color: getColor('gray-3') }} className="text-sm">Preparando seu Pix...</Text>
      </Card>
    );

  if (step.kind === 'needs-cpf')
    return (
      <Card className="w-full gap-3">
        <Text style={{ color: getColor('black') }} className="text-base font-semibold">Quase lá!</Text>
        <Text style={{ color: getColor('gray-3') }} className="text-sm">{step.message}</Text>
        <Input inputType="cpf" placeholder="000.000.000-00" value={cpf} onChange={setCpf} className="h-12" />
        <Button
          color="violet"
          disabled={getDigits(cpf).length !== CPF_LENGTH}
          action={() => requestCharge(getDigits(cpf))}
        >
          Gerar Pix
        </Button>
      </Card>
    );

  if (step.kind === 'error')
    return (
      <Card className="w-full gap-3">
        <Text style={{ color: getColor('gray-3') }} className="text-sm">{step.message}</Text>
        <Button color="violet" type="outline" action={() => requestCharge()}>Tentar de novo</Button>
      </Card>
    );

  return <PixChargeView charge={step.charge} />;
}

function PixChargeView({ charge }: { charge: PixCharge }) {
  const copy = async () => {
    Clipboard.setString(charge.copyAndPaste);
    await Haptics.notificationAsync(Haptics.NotificationFeedbackType.Success);
    toastSuccessMessage('Código copiado. Agora é só colar no app do banco');
  };

  return (
    <Card className="items-center w-full gap-3">
      <Text style={{ color: getColor('black') }} className="text-base font-semibold">
        Pix de {formatMoney(charge.amount)} pronto!
      </Text>
      {charge.qrCodeImageBase64 ? (
        <Image
          source={{ uri: `data:image/png;base64,${charge.qrCodeImageBase64}` }}
          style={{ width: 200, height: 200 }}
        />
      ) : null}
      <Text style={{ color: getColor('gray-3') }} className="text-xs" numberOfLines={3}>
        {charge.copyAndPaste}
      </Text>
      <Button color="violet" className="w-full" action={copy}>Copiar código Pix</Button>
      {charge.expiresAt ? (
        <Text style={{ color: getColor('gray-3') }} className="text-xs">
          Vale até {getDateTimeToFront(new Date(charge.expiresAt))}
        </Text>
      ) : null}
      <Text style={{ color: getColor('gray-3') }} className="text-xs text-center">
        Assim que o banco confirmar, você volta para o jogo. Puxe a tela para atualizar.
      </Text>
    </Card>
  );
}

function getRejectionReason(error: unknown) {
  if (!(error instanceof Error))
    return FALLBACK_ERROR;

  const match = /^(Rejeitado|Falha): ([\s\S]+)$/.exec(error.message);
  return match ? match[2] : FALLBACK_ERROR;
}

// As rejeições de CPF da API (pedido do primeiro Pix, CPF inválido ou recusado pelo banco) citam "CPF".
function isCpfRejection(message: string) {
  return message.includes('CPF');
}
