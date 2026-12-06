export type ElectionScope = 'Municipal' | 'Regional' | 'National' | 'Supranational' | 'Custom';

export const ELECTION_SCOPES: readonly ElectionScope[] = [
  'Municipal',
  'Regional',
  'National',
  'Supranational',
  'Custom',
];

export const COMMON_POSITIONS: readonly string[] = [
  'Parliament',
  'President',
  'Prime Minister',
  'EU Parliament',
  'Mayor',
  'City Council',
  'Regional Assembly',
];

export const COMMON_BELIEFS: readonly string[] = [
  'Healthcare',
  'Education',
  'Climate Action',
  'Economy & Jobs',
  'Housing',
  'Digital Privacy',
  'Public Safety',
  'Anti-Corruption',
  'Tax Reform',
  'Civil Rights',
];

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
