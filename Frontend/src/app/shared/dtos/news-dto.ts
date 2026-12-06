import { ElectionScope } from './election-dto';

export type NewsItemType = 'ElectionAnnouncement' | 'PoliticalAction' | 'PromiseUpdate';
export type ActionOutcome = 'Positive' | 'Neutral' | 'Negative';

export const NEWS_ITEM_TYPES: readonly NewsItemType[] = [
  'ElectionAnnouncement',
  'PoliticalAction',
  'PromiseUpdate',
];

export const ACTION_OUTCOMES: readonly ActionOutcome[] = ['Positive', 'Neutral', 'Negative'];

export interface NewsItemDto {
  id: string;
  title: string;
  summary: string;
  type: NewsItemType | string;
  outcome: ActionOutcome | string;
  scope: ElectionScope | string;
  country?: string;
  region?: string;
  city?: string;
  isRelevantToPromise: boolean;
  promiseReference?: string;
  sourceUrl?: string;
  basePoints: number;
  promiseMultiplier: number;
  awardedPoints: number;
  candidateProfileId?: string;
  candidateName?: string;
  electionId?: string;
  electionTitle?: string;
  publishedAt: string;
}

export interface CreateNewsItemDto {
  title: string;
  summary: string;
  type: NewsItemType | string;
  outcome: ActionOutcome | string;
  scope: ElectionScope | string;
  country?: string;
  region?: string;
  city?: string;
  isRelevantToPromise: boolean;
  promiseReference?: string;
  sourceUrl?: string;
  candidateProfileId?: string;
  electionId?: string;
}

export interface NewsFilterDto {
  scope?: string;
  country?: string;
  region?: string;
  city?: string;
  type?: string;
  candidateId?: string;
  electionId?: string;
  promiseRelevantOnly?: boolean;
}

export interface CandidateScoreDto {
  candidateId: string;
  candidateName: string;
  totalPoints: number;
  actionsCount: number;
  promiseRelevantActionsCount: number;
}

export interface PartyScoreDto {
  partyId: string;
  partyName: string;
  memberCount: number;
  totalPoints: number;
  averagePointsPerMember: number;
}

export interface AccountabilityScoreboardDto {
  candidates: CandidateScoreDto[];
  parties: PartyScoreDto[];
}
