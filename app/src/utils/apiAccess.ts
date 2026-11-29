export function isForbiddenError(error: unknown): boolean {
  if (!(error instanceof Error))
    return false;

  const message = error.message;
  return message.includes('StatusCode: 403')
    || message.includes('Rejeitado:') && (
      message.includes('participantes')
      || message.includes('própria lista')
      || message.includes('Só o dono')
      || message.includes('Só a conta da arena')
    );
}

export function friendlyApiError(error: unknown, fallback: string): string {
  if (!(error instanceof Error))
    return fallback;

  if (error.message.startsWith('Rejeitado:'))
    return error.message.slice('Rejeitado:'.length).trim() || fallback;

  if (isForbiddenError(error))
    return 'Essa parte do desafio é de quem está na partida';

  return error.message || fallback;
}
