// Colour helpers: contrast ratios for the style guide.

export type Rgb = [r: number, g: number, b: number];

/** Parses #rgb, #rrggbb, rgb(…) and rgba(…), including the space-separated syntax. */
export function parseColor(value: string): { rgb: Rgb; alpha: number } | null {
  const v = value.trim();
  const hex = /^#([0-9a-f]{3}|[0-9a-f]{6})$/i.exec(v)?.[1];
  if (hex) {
    const full = hex.length === 3 ? [...hex].map((c) => c + c).join('') : hex;
    const n = Number.parseInt(full, 16);
    return { rgb: [(n >> 16) & 255, (n >> 8) & 255, n & 255], alpha: 1 };
  }
  const fn = /^rgba?\(([^)]+)\)$/i.exec(v)?.[1];
  if (fn) {
    const parts = fn
      .split(/[\s,/]+/)
      .filter(Boolean)
      .map(Number.parseFloat);
    const [r = 0, g = 0, b = 0, a = 1] = parts;
    return { rgb: [r, g, b], alpha: a };
  }
  return null;
}

/** Blends a translucent colour over an opaque background. */
export function composite(fg: { rgb: Rgb; alpha: number }, bg: Rgb): Rgb {
  const mix = (f: number, b: number) => Math.round(f * fg.alpha + b * (1 - fg.alpha));
  return [mix(fg.rgb[0], bg[0]), mix(fg.rgb[1], bg[1]), mix(fg.rgb[2], bg[2])];
}

export function luminance([r, g, b]: Rgb): number {
  const channel = (c: number) => {
    const s = c / 255;
    return s <= 0.03928 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * channel(r) + 0.7152 * channel(g) + 0.0722 * channel(b);
}

export function contrastRatio(a: Rgb, b: Rgb): number {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x) as [number, number];
  return (hi + 0.05) / (lo + 0.05);
}
