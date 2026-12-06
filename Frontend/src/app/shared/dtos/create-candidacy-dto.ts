import { RegisterCandidateElectionDto } from './candidate-election-dto';

export interface CreateCandidateDto {
  firstName: string;
  lastName: string;
  bio?: string;
  linkedInUrl?: string;
  agenda: string;
  keyWords?: string[];
  beliefs?: string[];
  partyIds: string[];
  elections?: RegisterCandidateElectionDto[];
}
