import { Inbox, Plus, Settings, Trash2, WifiOff } from 'lucide-react';
import { useState, type ReactNode } from 'react';

import { NightScene } from '@/components/brand/NightScene';
import { PageContainer } from '@/components/layout/PageContainer';
import {
  Button,
  ConfirmDialog,
  Pagination,
  SearchInput,
  TagInput,
  CodeInput,
  Cover,
  Dialog,
  DialogClose,
  DialogContent,
  DialogTrigger,
  EmptyState,
  ErrorState,
  Field,
  Input,
  Menu,
  MenuContent,
  MenuItem,
  MenuSeparator,
  MenuTrigger,
  Notice,
  PasswordInput,
  RadioGroup,
  Select,
  Skeleton,
  Spinner,
  Switch,
  Textarea,
  toast,
  Tooltip,
  TypeBadge,
} from '@/components/ui';
import type { ArticleSummaryDto, ArticleType, RelationshipDto } from '@/api/generated/model';
import { ArticleRow } from '@/features/articles/ArticleRow';
import { TypeFilter } from '@/features/articles/TypeFilter';
import { RelationshipItem } from '@/features/relationships/RelationshipsPanel';
import { ARTICLE_TYPE_LIST, ARTICLE_TYPES } from '@/lib/article-types';

import { SwatchGroup, type SwatchSpec } from './Swatches';

const SECTIONS = [
  ['colour', 'Colour'],
  ['type', 'Typography'],
  ['space', 'Space and shape'],
  ['buttons', 'Buttons'],
  ['forms', 'Form controls'],
  ['overlays', 'Overlays'],
  ['lists', 'Lists and filters'],
  ['feedback', 'Feedback and states'],
  ['articles', 'Article types'],
  ['scene', 'Night scene'],
] as const;

const COLOUR_GROUPS: { title: string; swatches: SwatchSpec[] }[] = [
  {
    title: 'Surfaces',
    swatches: [
      { token: 'surface', against: 'ink' },
      { token: 'surface-raised', against: 'ink' },
      { token: 'surface-hover', against: 'ink' },
      { token: 'surface-sunken', against: 'ink' },
      { token: 'hairline', against: 'surface' },
      { token: 'hairline-strong', against: 'surface' },
    ],
  },
  {
    title: 'Ink',
    swatches: [
      { token: 'ink', against: 'surface' },
      { token: 'ink-muted', against: 'surface' },
      { token: 'ink-faint', against: 'surface' },
    ],
  },
  {
    title: 'Accent and status',
    swatches: [
      { token: 'accent', against: 'accent-ink' },
      { token: 'accent-hover', against: 'accent-ink' },
      { token: 'accent-soft', against: 'ink' },
      { token: 'danger', against: 'surface' },
      { token: 'success', against: 'surface' },
      { token: 'warning', against: 'surface' },
    ],
  },
  {
    title: 'Header and footer',
    swatches: [
      { token: 'header-bg', against: 'header-ink' },
      { token: 'header-ink-muted', against: 'header-bg' },
      { token: 'footer-bg', against: 'footer-ink' },
      { token: 'footer-ink-muted', against: 'footer-bg' },
    ],
  },
  {
    title: 'Article types',
    swatches: ARTICLE_TYPE_LIST.map((t) => ({
      token: `type-${t.toLowerCase()}`,
      against: 'surface',
    })),
  },
];

const TYPE_SCALE = [
  ['4xl', 'text-4xl'],
  ['3xl', 'text-3xl'],
  ['2xl', 'text-2xl'],
  ['xl', 'text-xl'],
  ['lg', 'text-lg'],
  ['md', 'text-md'],
  ['base', 'text-base'],
  ['sm', 'text-sm'],
  ['xs', 'text-xs'],
] as const;

const SPACING = [1, 2, 3, 4, 6, 8, 12, 16] as const;
const SPACING_CLASSES: Record<(typeof SPACING)[number], string> = {
  1: 'w-1',
  2: 'w-2',
  3: 'w-3',
  4: 'w-4',
  6: 'w-6',
  8: 'w-8',
  12: 'w-12',
  16: 'w-16',
};

const GENRES = [
  { value: 'high fantasy', label: 'High fantasy' },
  { value: 'sci-fi', label: 'Science fiction' },
  { value: 'cozy mystery', label: 'Cozy mystery' },
  { value: 'post-apocalyptic', label: 'Post-apocalyptic' },
];

const SAMPLE_ARTICLE: ArticleSummaryDto = {
  id: 'sample-article',
  worldId: 'sample-world',
  title: 'King Juozas II',
  type: 'Character',
  summary:
    'The last king of Valderia to ride into battle himself. Crowned at twenty-five, killed at the Ashen Ford.',
  startYear: 451,
  endYear: 500,
  tags: ['royalty'],
  coverImageUrl: null,
  updatedAt: '2026-10-06T00:00:00Z',
  _links: {},
};

const SAMPLE_RELATIONSHIP: RelationshipDto = {
  id: 'sample-relationship',
  worldId: 'sample-world',
  type: 'ruled',
  description: 'Crowned after his father died.',
  startYear: 476,
  endYear: 501,
  source: { id: 'a', title: 'King Juozas II', type: 'Character' },
  target: { id: 'b', title: 'Kingdom of Valderia', type: 'Place' },
  direction: 'Outgoing',
  createdAt: '2026-10-06T00:00:00Z',
  updatedAt: '2026-10-06T00:00:00Z',
  _links: { update: { href: '#', method: 'PUT' }, delete: { href: '#', method: 'DELETE' } },
};

function Section({
  id,
  title,
  intro,
  children,
}: {
  id: string;
  title: string;
  intro?: string;
  children: ReactNode;
}) {
  return (
    <section id={id} className="flex scroll-mt-24 flex-col gap-6 border-t border-hairline pt-10">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl text-ink">{title}</h2>
        {intro && <p className="max-w-prose text-ink-muted">{intro}</p>}
      </div>
      {children}
    </section>
  );
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid grid-cols-1 gap-3 md:grid-cols-12 md:items-center">
      <p className="text-sm text-ink-faint md:col-span-2">{label}</p>
      <div className="flex flex-wrap items-center gap-3 md:col-span-10">{children}</div>
    </div>
  );
}

export default function StyleguidePage() {
  const [visible, setVisible] = useState(true);
  const [genre, setGenre] = useState<string | undefined>('high fantasy');
  const [articleType, setArticleType] = useState<string>('Character');
  const [sort, setSort] = useState('updated');
  const [code, setCode] = useState('');
  const [tags, setTags] = useState(['royalty', 'house vardas']);
  const [query, setQuery] = useState('');
  const [typeFilter, setTypeFilter] = useState<ArticleType | null>(null);
  const [page, setPage] = useState(2);
  const [confirmOpen, setConfirmOpen] = useState(false);

  return (
    <PageContainer className="grid grid-cols-1 gap-10 py-12 lg:grid-cols-12 lg:gap-gutter-lg">
      <title>Style guide – Dreamweaver</title>

      <aside className="lg:col-span-3">
        <nav aria-label="Style guide sections" className="lg:sticky lg:top-24">
          <h1 className="text-3xl text-ink">Style guide</h1>
          <p className="mt-2 text-sm text-ink-muted">
            Every token and component in one place. Edit{' '}
            <code className="text-ink">tokens.css</code> and this page shows the result.
          </p>
          <ul className="mt-6 hidden flex-col gap-1.5 text-sm lg:flex">
            {SECTIONS.map(([id, label]) => (
              <li key={id}>
                <a
                  href={`#${id}`}
                  className="text-ink-muted transition-colors duration-fast hover:text-accent"
                >
                  {label}
                </a>
              </li>
            ))}
          </ul>
        </nav>
      </aside>

      <div className="flex min-w-0 flex-col gap-14 lg:col-span-9">
        <Section
          id="colour"
          title="Colour"
          intro="Semantic tokens only. Each swatch shows its contrast against the colour it's paired with."
        >
          {COLOUR_GROUPS.map((group) => (
            <SwatchGroup key={group.title} title={group.title} swatches={group.swatches} />
          ))}
        </Section>

        <Section
          id="type"
          title="Typography"
          intro="Newsreader for headings and reading, Instrument Sans for the interface. Scale ratio 1.25."
        >
          <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
            <div className="flex flex-col gap-1 rounded-sm border border-hairline p-5">
              <p className="text-sm text-ink-faint">Display and body: Newsreader</p>
              <p className="font-display text-3xl text-ink">The Ashen Ford, year 500</p>
              <p className="font-body text-md text-ink-muted italic">
                Italic for asides and quotations.
              </p>
            </div>
            <div className="flex flex-col gap-1 rounded-sm border border-hairline p-5">
              <p className="text-sm text-ink-faint">Interface: Instrument Sans</p>
              <p className="font-ui text-2xl text-ink">Save changes</p>
              <p className="font-ui text-sm text-ink-muted">Labels, buttons, menus and metadata.</p>
            </div>
          </div>

          <ul className="flex flex-col divide-y divide-hairline">
            {TYPE_SCALE.map(([name, cls]) => (
              <li key={name} className="grid grid-cols-12 items-baseline gap-4 py-3">
                <span className="col-span-2 text-xs text-ink-faint">{name}</span>
                <span className={`col-span-10 truncate font-display text-ink ${cls}`}>
                  Kingdom of Valderia
                </span>
              </li>
            ))}
          </ul>

          <div className="rounded-sm border border-hairline p-6 md:p-8">
            <p className="mb-4 text-sm text-ink-faint">Prose (article content)</p>
            <div className="prose">
              <h2>The crossing at the Ashen Ford</h2>
              <p>
                The river was low that autumn, low enough that the northern host could wade it at
                dawn. Juozas II had held the ford for three days with fewer than four hundred
                spears, and by the fourth the ash from the burning fields lay so thick on the water
                that the scouts named the place for it.
              </p>
              <ul>
                <li>The royal guard held the eastern bank.</li>
                <li>The levies of Kaunė arrived on the second night.</li>
              </ul>
              <blockquote>No crown is worth a river of this colour.</blockquote>
              <p>
                Chroniclers disagree on what came next. See{' '}
                <a href="#type">the chronicle of Rasa</a> for the account most often repeated in the
                capital.
              </p>
            </div>
          </div>
        </Section>

        <Section
          id="space"
          title="Space and shape"
          intro="A 4px spacing scale, two radii, and hairlines before shadows."
        >
          <div className="flex flex-col gap-2">
            {SPACING.map((step) => (
              <div key={step} className="flex items-center gap-4">
                <span className="w-16 text-xs text-ink-faint tabular-nums">{step * 4}px</span>
                <span className={`h-3 rounded-sm bg-accent ${SPACING_CLASSES[step]}`} />
              </div>
            ))}
          </div>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
            <div className="flex h-24 items-end rounded-sm border border-hairline p-3 text-xs text-ink-faint">
              radius-sm, hairline
            </div>
            <div className="flex h-24 items-end rounded-md border border-hairline-strong p-3 text-xs text-ink-faint">
              radius-md, hairline-strong
            </div>
            <div className="flex h-24 items-end rounded-md bg-surface-raised p-3 text-xs text-ink-faint shadow-overlay">
              shadow-overlay
            </div>
          </div>
        </Section>

        <Section
          id="buttons"
          title="Buttons"
          intro="Hover, press and Tab through them to see the focus ring."
        >
          <Row label="Primary">
            <Button>Create world</Button>
            <Button icon={<Plus className="size-4" />}>New article</Button>
            <Button loading>Saving</Button>
            <Button disabled>Disabled</Button>
          </Row>
          <Row label="Secondary">
            <Button variant="secondary">Cancel</Button>
            <Button variant="secondary" loading>
              Loading
            </Button>
            <Button variant="secondary" disabled>
              Disabled
            </Button>
          </Row>
          <Row label="Ghost">
            <Button variant="ghost" icon={<Settings className="size-4" />}>
              Settings
            </Button>
            <Button variant="ghost" disabled>
              Disabled
            </Button>
          </Row>
          <Row label="Danger">
            <Button variant="danger" icon={<Trash2 className="size-4" />}>
              Delete world
            </Button>
            <Button variant="danger" loading>
              Deleting
            </Button>
          </Row>
          <Row label="Sizes">
            <Button size="sm">Small</Button>
            <Button size="md">Medium</Button>
            <Tooltip content="New article">
              <Button size="icon" variant="secondary" aria-label="New article">
                <Plus className="size-4" />
              </Button>
            </Tooltip>
            <Tooltip content="Delete">
              <Button size="icon-sm" variant="ghost" aria-label="Delete">
                <Trash2 className="size-4" />
              </Button>
            </Tooltip>
          </Row>
          <Row label="Links">
            <a href="#buttons" className="content-link text-md">
              Content link in prose
            </a>
          </Row>
        </Section>

        <Section
          id="forms"
          title="Form controls"
          intro="Labels above, helper or error below, required fields marked."
        >
          <div className="grid grid-cols-1 gap-x-gutter-lg gap-y-6 md:grid-cols-2">
            <Field label="World name" required helper="2 to 100 characters.">
              <Input defaultValue="Valderia" />
            </Field>
            <Field label="Title" required error="Title is required.">
              <Input defaultValue="" placeholder="e.g. King Juozas II" />
            </Field>
            <Field label="Password" required>
              <PasswordInput defaultValue="Mira12345" />
            </Field>
            <Field label="Cover image URL" helper="An https:// link or a path starting with /.">
              <Input type="url" placeholder="https://" />
            </Field>
            <Field label="Genre">
              <Select
                value={genre}
                onValueChange={setGenre}
                options={GENRES}
                placeholder="Pick a genre"
              />
            </Field>
            <Field label="Start year">
              <Input type="number" defaultValue={451} />
            </Field>
            <Field label="Disabled">
              <Input disabled defaultValue="Can't edit this" />
            </Field>
            <Field label="Accent colour">
              <Input type="color" defaultValue="#f7b597" />
            </Field>
            <Field
              label="Summary"
              helper="Up to 300 characters, shown on cards."
              className="md:col-span-2"
            >
              <Textarea defaultValue="A river kingdom of ash-grey fields and old oaths, ruled from the hill city of Kaunė." />
            </Field>
            <Switch
              checked={visible}
              onCheckedChange={setVisible}
              label="Public world"
              description="Anyone can read a public world. Only you can edit it."
              className="md:col-span-2"
            />
            <div className="flex flex-col gap-2">
              <p className="text-sm font-medium text-ink" id="sg-sort">
                Sort by
              </p>
              <RadioGroup
                aria-labelledby="sg-sort"
                value={sort}
                onValueChange={setSort}
                options={[
                  { value: 'updated', label: 'Recently updated' },
                  { value: 'name', label: 'Name' },
                ]}
              />
            </div>
            <Field label="Authentication code" helper="Paste the code or type it digit by digit.">
              <CodeInput value={code} onValueChange={setCode} />
            </Field>
            <Field label="Tags" helper="Press Enter or comma after each tag.">
              <TagInput value={tags} onChange={setTags} />
            </Field>
            <div className="flex flex-col gap-2 md:col-span-2">
              <p className="text-sm font-medium text-ink" id="sg-type">
                Article type
              </p>
              <RadioGroup
                aria-labelledby="sg-type"
                variant="tiles"
                value={articleType}
                onValueChange={setArticleType}
                options={ARTICLE_TYPE_LIST.map((t) => {
                  const Icon = ARTICLE_TYPES[t].icon;
                  return {
                    value: t,
                    label: ARTICLE_TYPES[t].label,
                    icon: <Icon className="size-5" />,
                  };
                })}
              />
            </div>
          </div>
        </Section>

        <Section id="overlays" title="Overlays">
          <Row label="Dialog">
            <Dialog>
              <DialogTrigger asChild>
                <Button variant="danger" icon={<Trash2 className="size-4" />}>
                  Delete world
                </Button>
              </DialogTrigger>
              <DialogContent
                size="sm"
                title="Delete Valderia?"
                description="This also deletes its 18 articles and 30 relationships. It can't be undone."
                footer={
                  <>
                    <DialogClose asChild>
                      <Button variant="secondary">Cancel</Button>
                    </DialogClose>
                    <DialogClose asChild>
                      <Button variant="danger" onClick={() => toast.success('Deleted Valderia')}>
                        Delete world
                      </Button>
                    </DialogClose>
                  </>
                }
              />
            </Dialog>
          </Row>
          <Row label="Confirm">
            <Button variant="secondary" onClick={() => setConfirmOpen(true)}>
              Delete an article
            </Button>
            <ConfirmDialog
              open={confirmOpen}
              onOpenChange={setConfirmOpen}
              title="Delete King Juozas II?"
              description="This also deletes its 13 relationships with other articles. It can't be undone."
              confirmLabel="Delete article"
              onConfirm={() => {
                setConfirmOpen(false);
                toast.success('Article deleted');
              }}
            />
          </Row>
          <Row label="Menu">
            <Menu>
              <MenuTrigger asChild>
                <Button variant="secondary">Open menu</Button>
              </MenuTrigger>
              <MenuContent align="start">
                <MenuItem icon={<Settings className="size-4" />}>World settings</MenuItem>
                <MenuItem icon={<Plus className="size-4" />}>New article</MenuItem>
                <MenuSeparator />
                <MenuItem icon={<Trash2 className="size-4" />} tone="danger">
                  Delete world
                </MenuItem>
              </MenuContent>
            </Menu>
          </Row>
          <Row label="Toasts">
            <Button
              variant="secondary"
              onClick={() => toast.success('World saved', 'Valderia is up to date.')}
            >
              Success
            </Button>
            <Button
              variant="secondary"
              onClick={() =>
                toast.error("Couldn't save", 'The title is already used in this world.')
              }
            >
              Error
            </Button>
            <Button
              variant="secondary"
              onClick={() => toast.info('Your session has ended', 'Log in again to continue.')}
            >
              Info
            </Button>
          </Row>
        </Section>

        <Section
          id="lists"
          title="Lists and filters"
          intro="Search, type chips and paging for long lists; an article row and a connection."
        >
          <SearchInput
            label="Search articles"
            placeholder="Search titles, summaries and tags"
            value={query}
            onSearch={setQuery}
            className="max-w-prose"
          />
          <TypeFilter value={typeFilter} onChange={setTypeFilter} />
          <div className="grid grid-cols-1 gap-x-gutter-lg gap-y-6 md:grid-cols-2">
            <div>
              <p className="mb-1 text-sm text-ink-faint">Article row</p>
              <ArticleRow article={SAMPLE_ARTICLE} />
            </div>
            <div>
              <p className="mb-1 text-sm text-ink-faint">Connection (hover for actions)</p>
              <ul>
                <RelationshipItem
                  relationship={SAMPLE_RELATIONSHIP}
                  canEdit
                  onPreview={() => toast.info('Opens the article preview')}
                />
              </ul>
            </div>
          </div>
          <Pagination page={page} pageSize={8} totalCount={30} onPageChange={setPage} />
        </Section>

        <Section
          id="feedback"
          title="Feedback and states"
          intro="Every data view has a loading, an empty and an error state."
        >
          <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
            <Notice>Changes are saved when you press Save, or Ctrl+S.</Notice>
            <Notice tone="error">Wrong email or password.</Notice>
          </div>
          <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
            <EmptyState
              icon={<Inbox className="size-6" />}
              title="No articles yet"
              action={
                <Button size="sm" icon={<Plus className="size-4" />}>
                  Write the first article
                </Button>
              }
            >
              Start with a character or a place. You can connect them later.
            </EmptyState>
            <ErrorState
              icon={<WifiOff className="size-6" />}
              title="Couldn't load the worlds"
              action={
                <Button size="sm" variant="secondary">
                  Try again
                </Button>
              }
            >
              Could not reach the server. Check your connection.
            </ErrorState>
          </div>
          <div className="grid grid-cols-1 items-center gap-4 md:grid-cols-12">
            <div className="flex flex-col gap-2 md:col-span-8">
              <Skeleton className="h-6 w-1/2" />
              <Skeleton className="h-4 w-full" />
              <Skeleton className="h-4 w-3/4" />
            </div>
            <div className="flex items-center gap-3 text-sm text-ink-muted md:col-span-4">
              <Spinner /> Loading
            </div>
          </div>
        </Section>

        <Section
          id="articles"
          title="Article types"
          intro="Each type has its own colour and icon. Missing or broken images fall back to a contour pattern."
        >
          <div className="flex flex-wrap gap-2">
            {ARTICLE_TYPE_LIST.map((t) => (
              <TypeBadge key={t} type={t} />
            ))}
          </div>
          <ul className="grid grid-cols-2 gap-4 md:grid-cols-4">
            {ARTICLE_TYPE_LIST.map((t) => (
              <li key={t} className="flex flex-col gap-2">
                <Cover src={null} alt="" type={t} className="rounded-sm" />
                <span className="text-xs text-ink-faint">{ARTICLE_TYPES[t].label} fallback</span>
              </li>
            ))}
            <li className="flex flex-col gap-2">
              <Cover src={null} alt="" className="rounded-sm" />
              <span className="text-xs text-ink-faint">World fallback</span>
            </li>
            <li className="flex flex-col gap-2">
              <Cover src="/images/does-not-exist.jpg" alt="" type="Place" className="rounded-sm" />
              <span className="text-xs text-ink-faint">Broken image URL</span>
            </li>
          </ul>
        </Section>

        <Section
          id="scene"
          title="Night scene"
          intro="The one decorative element. Full sky for heroes and auth pages, ridges only for the footer."
        >
          <div className="overflow-hidden rounded-md border border-hairline">
            <NightScene className="h-64 w-full" />
          </div>
          <div className="overflow-hidden rounded-md border border-hairline bg-surface">
            <NightScene variant="ridges" className="h-auto w-full" />
          </div>
        </Section>
      </div>
    </PageContainer>
  );
}
