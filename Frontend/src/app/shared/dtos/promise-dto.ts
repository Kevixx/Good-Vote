import { NewsItemDto } from './news-dto';

export type PromiseStatus = 'Proposed' | 'InProgress' | 'Fulfilled' | 'Compromised' | 'Broken';

export const PROMISE_STATUSES: readonly PromiseStatus[] = [
  'Proposed',
  'InProgress',
  'Fulfilled',
  'Compromised',
  'Broken',
];

export interface PromiseStatusUpdateDto {
  id: string;
  previousStatus: PromiseStatus | string;
  newStatus: PromiseStatus | string;
  rationale: string;
  evidenceUrl?: string;
  changedAt: string;
}

export interface CandidatePromiseDto {
  id: string;
  candidateProfileId: string;
  electionId?: string;
  electionTitle?: string;
  title: string;
  details: string;
  topic: string;
  status: PromiseStatus | string;
  targetDate?: string;
  createdAt: string;
  updatedAt: string;
  statusHistory: PromiseStatusUpdateDto[];
}

export interface CreatePromiseDto {
  title: string;
  details: string;
  topic: string;
  electionId?: string;
  targetDate?: string;
}

export interface UpdatePromiseStatusDto {
  newStatus: PromiseStatus | string;
  rationale: string;
  evidenceUrl?: string;
}

export interface CandidateScorecardDto {
  candidateId: string;
  totalPoints: number;
  totalPromises: number;
  fulfilledCount: number;
  inProgressCount: number;
  proposedCount: number;
  compromisedCount: number;
  brokenCount: number;
  fulfillmentRatePercent: number;
  promises: CandidatePromiseDto[];
  recentActions: NewsItemDto[];
}
