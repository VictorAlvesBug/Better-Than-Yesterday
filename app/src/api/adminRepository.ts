import { backendApi } from '../utils/apiUtils';

export default function createAdminRepository() {
  const moveInTime = (daysAmount: number) => backendApi.moveInTime(daysAmount);

  return {
    moveInTime,
  };
}
