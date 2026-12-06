import { ElectionScope } from '../constants/civic-catalog';

export {
  COMMON_BELIEFS,
  COMMON_POSITIONS,
  ELECTION_SCOPES,
  type ElectionScope,
} from '../constants/civic-catalog';

export interface ElectionDto {
  id: string;
  title: string;
  description: string;
  scope: ElectionScope | string;
  country?: string;
  region?: string;
  city?: string;
  positions: string[];
  startDate: string;
  endDate: string;
  createdAt?: string;
}
