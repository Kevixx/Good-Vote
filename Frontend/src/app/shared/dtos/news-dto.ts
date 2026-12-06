import { ElectionScope } from './election-dto';

export type NewsItemType =
  | 'ElectionAnnouncement'
  | 'PoliticalAction'
  | 'PromiseUpdate'
  | 'LawOrReform';
export type ActionOutcome = 'Positive' | 'Neutral' | 'Negative';
export type LawAttachmentRole = 'Sponsored' | 'VotedFor' | 'VotedAgainst' | 'Abstained';
export type ReactionType = 'Support' | 'Dispute';

export const NEWS_ITEM_TYPES: readonly NewsItemType[] = [
  'ElectionAnnouncement',
  'PoliticalAction',
  'PromiseUpdate',
  'LawOrReform',
];

export const ACTION_OUTCOMES: readonly ActionOutcome[] = ['Positive', 'Neutral', 'Negative'];

export const LAW_ATTACHMENT_ROLES: readonly LawAttachmentRole[] = [
  'Sponsored',
  'VotedFor',
  'VotedAgainst',
  'Abstained',
];

export interface NewsItemPoliticianAttachmentDto {
  candidateProfileId: string;
  candidateName: string;
  role: LawAttachmentRole | string;
  outcome: ActionOutcome | string;
  isRelevantToPromise: boolean;
  awardedPoints: number;
}

export interface AttachPoliticianToLawDto {
  candidateProfileId: string;
  role: LawAttachmentRole | string;
  outcome: ActionOutcome | string;
  isRelevantToPromise: boolean;
}

export interface SummarizeLawRequestDto {
  title: string;
  documentText: string;
}

export interface LawSummaryDto {
  plainLanguageSummary: string;
  keyImpacts: string[];
  engine: string;
}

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
  sourceName?: string;
  sourceTier?: string;
  sourceOwnership?: string;
  externalSourceId?: string;
  lawDocumentText?: string;
  aiSummary?: string;
  basePoints: number;
  promiseMultiplier: number;
  awardedPoints: number;
  supportCount?: number;
  disputeCount?: number;
  peerVerificationPoints?: number;
  effectivePoints?: number;
  candidateProfileId?: string;
  candidateName?: string;
  electionId?: string;
  electionTitle?: string;
  politicianAttachments?: NewsItemPoliticianAttachmentDto[];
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
  sourceName?: string;
  sourceTier?: string;
  sourceOwnership?: string;
  externalSourceId?: string;
  lawDocumentText?: string;
  aiSummary?: string;
  candidateProfileId?: string;
  electionId?: string;
  politicianAttachments?: AttachPoliticianToLawDto[];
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
