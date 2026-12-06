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
  'Anti-Corruption',
  'Civil Rights',
  'Climate Action',
  'Digital Privacy',
  'Economy & Jobs',
  'Education',
  'Healthcare',
  'Housing',
  'Public Safety',
  'Tax Reform',
];
