import { useMemo } from 'react';
import createAdminRepository from '../api/adminRepository';
import createCheckinRepository from '../api/checkinRepository';
import createNotificationRepository from '../api/notificationRepository';
import createPenaltyRepository from '../api/penaltyRepository';
import createChallengeRepository from '../api/challengeRepository';
import createRankingRepository from '../api/rankingRepository';
import createUserRepository from '../api/userRepository';

export function useRepositories() {
  return useMemo(
    () => ({
      challenge: createChallengeRepository(),
      checkin: createCheckinRepository(),
      ranking: createRankingRepository(),
      penalty: createPenaltyRepository(),
      user: createUserRepository(),
      notification: createNotificationRepository(),
      admin: createAdminRepository(),
    }),
    []
  );
}
