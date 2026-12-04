import { createContext, useContext } from 'react';

import type { WorldDto } from '@/api/generated/model';

export interface WorldContextValue {
  world: WorldDto;
  /** From the world's permission-aware _links: present only when the caller may edit. */
  canEdit: boolean;
  canDelete: boolean;
}

export const WorldContext = createContext<WorldContextValue | null>(null);

/** The world loaded by WorldLayout for every /worlds/:worldId/* page. */
export function useCurrentWorld(): WorldContextValue {
  const value = useContext(WorldContext);
  if (!value) throw new Error('useCurrentWorld must be used inside <WorldLayout>');
  return value;
}
