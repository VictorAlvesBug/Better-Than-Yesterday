export function isForbiddenError(error: unknown): boolean {
  if (!(error instanceof Error))
    return false;

  const message = error.message;
  return message.includes('StatusCode: 403')
    || message.includes('participantes')
    || message.includes('própria lista')
    || message.includes('Só o dono do desafio')
    || message.includes('Só a conta da arena');
}

export function apiErrorMessage(error: unknown, fallback: string): string {
  if (!(error instanceof Error))
    return fallback;

  if (error.message.startsWith('Rejeitado: '))
    return error.message.slice('Rejeitado: '.length);

  if (error.message.includes('StatusCode: 403'))
    return 'Essa área é só para quem está na partida';

  if (error.message.includes('StatusCode: 404'))
    return fallback;

  return error.message || fallback;
}
