import { ElectionScope } from './election-dto';

export interface CreateElectionDto {
  title: string;
  description: string;
  scope?: ElectionScope | string;
  country?: string;
  region?: string;
  city?: string;
  positions?: string[];
  startDate: string;
  endDate: string;
}
