import {
  CalendarDays,
  Gem,
  MapPin,
  ScrollText,
  Shield,
  UserRound,
  type LucideIcon,
} from 'lucide-react';

import { ArticleType } from '@/api/generated/model';

// Everything the UI needs to know about an article type, in one place.
// Class names are written out in full so Tailwind can find them.

export interface ArticleTypeMeta {
  label: string;
  plural: string;
  icon: LucideIcon;
  /** Text/icon colour on the normal surface. */
  ink: string;
  /** Tinted background for badges and image fallbacks. */
  bg: string;
  /** How StartYear / EndYear read for this type. */
  years: [start: string, end: string];
}

export const ARTICLE_TYPES: Record<ArticleType, ArticleTypeMeta> = {
  Character: {
    label: 'Character',
    plural: 'Characters',
    icon: UserRound,
    ink: 'text-type-character',
    bg: 'bg-type-character-bg',
    years: ['Born', 'Died'],
  },
  Place: {
    label: 'Place',
    plural: 'Places',
    icon: MapPin,
    ink: 'text-type-place',
    bg: 'bg-type-place-bg',
    years: ['Founded', 'Abandoned'],
  },
  Event: {
    label: 'Event',
    plural: 'Events',
    icon: CalendarDays,
    ink: 'text-type-event',
    bg: 'bg-type-event-bg',
    years: ['Began', 'Ended'],
  },
  Organisation: {
    label: 'Organisation',
    plural: 'Organisations',
    icon: Shield,
    ink: 'text-type-organisation',
    bg: 'bg-type-organisation-bg',
    years: ['Founded', 'Dissolved'],
  },
  Item: {
    label: 'Item',
    plural: 'Items',
    icon: Gem,
    ink: 'text-type-item',
    bg: 'bg-type-item-bg',
    years: ['Made', 'Lost'],
  },
  Lore: {
    label: 'Lore',
    plural: 'Lore',
    icon: ScrollText,
    ink: 'text-type-lore',
    bg: 'bg-type-lore-bg',
    years: ['From', 'Until'],
  },
};

export const ARTICLE_TYPE_LIST = Object.values(ArticleType);
