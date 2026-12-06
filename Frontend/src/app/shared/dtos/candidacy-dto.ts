import { CandidateElectionDto } from './candidate-election-dto';

export interface CandidateDto {
  id: string;
  firstName: string;
  lastName: string;
  bio?: string;
  linkedInUrl?: string;
  agenda: string;
  keyWords?: string[];
  beliefs?: string[];
  partyIds: string[];
  partyNames?: string[];
  elections?: CandidateElectionDto[];
}
