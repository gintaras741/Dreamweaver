import { cn } from '@/lib/cn';
import { composite, contrastRatio, parseColor, type Rgb } from '@/lib/color';

export interface SwatchSpec {
  token: string;
  /** Token to measure contrast against (the colour this one is paired with). */
  against: string;
  /** Translucent tokens are blended over this one before measuring. */
  over?: string;
}

function readToken(name: string): string {
  return getComputedStyle(document.documentElement).getPropertyValue(`--color-${name}`).trim();
}

function resolve(name: string, over?: string): Rgb | null {
  const parsed = parseColor(readToken(name));
  if (!parsed) return null;
  if (parsed.alpha >= 1) return parsed.rgb;
  const base = parseColor(readToken(over ?? 'surface'));
  return base ? composite(parsed, base.rgb) : parsed.rgb;
}

function rating(ratio: number): { label: string; tone: string } {
  if (ratio >= 7) return { label: 'AAA', tone: 'text-success' };
  if (ratio >= 4.5) return { label: 'AA', tone: 'text-success' };
  if (ratio >= 3) return { label: 'AA large', tone: 'text-warning' };
  return { label: 'decorative', tone: 'text-ink-faint' };
}

function Swatch({ spec }: { spec: SwatchSpec }) {
  // Tokens are read from the live stylesheet, so the numbers follow any edit to tokens.css.
  const fg = resolve(spec.token, spec.over);
  const bg = resolve(spec.against, spec.over);
  const info = { value: readToken(spec.token), ratio: fg && bg ? contrastRatio(fg, bg) : null };

  const r = info?.ratio != null ? rating(info.ratio) : null;
  return (
    <li className="flex flex-col overflow-hidden rounded-sm border border-hairline">
      <div
        className="flex h-16 items-end justify-end p-2 text-xs"
        style={{
          backgroundColor: `var(--color-${spec.token})`,
          color: `var(--color-${spec.against})`,
        }}
      >
        Aa
      </div>
      <div className="flex flex-col gap-0.5 bg-surface-raised px-2.5 py-2 text-xs">
        <span className="font-medium text-ink">{spec.token}</span>
        <span className="truncate text-ink-faint">{info?.value}</span>
        {info?.ratio != null && r && (
          <span className={cn('tabular-nums', r.tone)}>
            {info.ratio.toFixed(1)}:1 on {spec.against}, {r.label}
          </span>
        )}
      </div>
    </li>
  );
}

export function SwatchGroup({ title, swatches }: { title: string; swatches: SwatchSpec[] }) {
  return (
    <div className="flex flex-col gap-3">
      <h3 className="text-lg text-ink">{title}</h3>
      <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-4">
        {swatches.map((s) => (
          <Swatch key={s.token} spec={s} />
        ))}
      </ul>
    </div>
  );
}
