export interface CandidateElectionDto {
  electionId: string;
  electionTitle?: string;
  electionScope?: string;
  position: string;
}

export interface RegisterCandidateElectionDto {
  electionId: string;
  position: string;
}
