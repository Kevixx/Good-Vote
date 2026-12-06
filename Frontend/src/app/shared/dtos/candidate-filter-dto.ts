export interface CandidateFilterDto {
  q?: string;
  beliefs?: string[];
  electionId?: string;
  scope?: string;
  position?: string;
  partyId?: string;
}
