// Geometry for the night landscape, generated once from a fixed seed so it never changes between
// renders. Layers go from the far mountains (1) to the near forest (5).

export const SCENE_WIDTH = 1600;
export const SCENE_HEIGHT = 600;
/** Where the footer's ridges-only crop starts (just above the highest ridge it shows). */
export const RIDGES_TOP = 300;

function mulberry32(seed: number) {
  let a = seed;
  return () => {
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

interface LayerSpec {
  base: number; // average ridge height (y)
  amplitude: number;
  sharpness: number; // 0 = rolling hills, 1 = jagged peaks
  frequency: number;
  trees: { count: number; minHeight: number; maxHeight: number };
}

const LAYERS: LayerSpec[] = [
  {
    base: 330,
    amplitude: 120,
    sharpness: 0.9,
    frequency: 0.0042,
    trees: { count: 0, minHeight: 0, maxHeight: 0 },
  },
  {
    base: 400,
    amplitude: 70,
    sharpness: 0.6,
    frequency: 0.006,
    trees: { count: 70, minHeight: 7, maxHeight: 12 },
  },
  {
    base: 455,
    amplitude: 45,
    sharpness: 0.35,
    frequency: 0.0075,
    trees: { count: 90, minHeight: 14, maxHeight: 24 },
  },
  {
    base: 505,
    amplitude: 32,
    sharpness: 0.2,
    frequency: 0.009,
    trees: { count: 70, minHeight: 26, maxHeight: 44 },
  },
  {
    base: 560,
    amplitude: 20,
    sharpness: 0.1,
    frequency: 0.011,
    trees: { count: 22, minHeight: 60, maxHeight: 120 },
  },
];

function ridgeFunction(spec: LayerSpec, random: () => number) {
  const octaves = [1, 2.1, 4.3].map((scale, i) => ({
    frequency: spec.frequency * scale,
    phase: random() * Math.PI * 2,
    weight: 1 / (i + 1) ** 1.3,
  }));
  const total = octaves.reduce((sum, o) => sum + o.weight, 0);
  return (x: number) => {
    let height = 0;
    for (const o of octaves) {
      const wave = Math.sin(x * o.frequency + o.phase);
      const smooth = (wave + 1) / 2;
      const jagged = 1 - Math.abs(wave);
      height += o.weight * (smooth * (1 - spec.sharpness) + jagged * spec.sharpness);
    }
    return spec.base - (height / total - 0.5) * 2 * spec.amplitude;
  };
}

/** A stylised pine: a narrow spire built from stacked, widening tiers. */
function pine(x: number, groundY: number, height: number): string {
  const width = height * 0.36;
  const tiers = 4;
  const right: string[] = [];
  const left: string[] = [];
  for (let i = 1; i <= tiers; i++) {
    const tierBottom = groundY - height * 0.08 - ((height * 0.92) / tiers) * (tiers - i);
    const outer = (width / 2) * (i / tiers);
    const inner = outer * 0.45;
    right.push(`L${(x + outer).toFixed(1)} ${tierBottom.toFixed(1)}`);
    if (i < tiers) right.push(`L${(x + inner).toFixed(1)} ${tierBottom.toFixed(1)}`);
    left.unshift(`L${(x - outer).toFixed(1)} ${tierBottom.toFixed(1)}`);
    if (i < tiers) left.unshift(`L${(x - inner).toFixed(1)} ${tierBottom.toFixed(1)}`);
  }
  const trunk = width * 0.06;
  return [
    `M${x.toFixed(1)} ${(groundY - height).toFixed(1)}`,
    ...right,
    `L${(x + trunk).toFixed(1)} ${(groundY - height * 0.08).toFixed(1)}`,
    `L${(x + trunk).toFixed(1)} ${(groundY + 4).toFixed(1)}`,
    `L${(x - trunk).toFixed(1)} ${(groundY + 4).toFixed(1)}`,
    `L${(x - trunk).toFixed(1)} ${(groundY - height * 0.08).toFixed(1)}`,
    ...left,
    'Z',
  ].join('');
}

function buildLayer(spec: LayerSpec, index: number, seed: number): string {
  const random = mulberry32(seed + index * 7919);
  const ridge = ridgeFunction(spec, random);

  const step = 8;
  // Shapes run a little past the bottom edge so anti-aliasing never shows the sky underneath.
  const bottom = SCENE_HEIGHT + 20;
  let path = `M0 ${bottom}L0 ${ridge(0).toFixed(1)}`;
  for (let x = step; x <= SCENE_WIDTH; x += step) path += `L${x} ${ridge(x).toFixed(1)}`;
  path += `L${SCENE_WIDTH} ${bottom}Z`;

  const { count, minHeight, maxHeight } = spec.trees;
  for (let i = 0; i < count; i++) {
    let x = random() * SCENE_WIDTH;
    // The nearest layer keeps its big trees towards the edges, framing the view.
    if (index === LAYERS.length - 1) {
      const side = random() < 0.5 ? 0 : 1;
      x = side === 0 ? random() * 380 : SCENE_WIDTH - random() * 380;
    }
    const height = minHeight + random() * (maxHeight - minHeight);
    path += pine(x, ridge(x) + 3, height);
  }
  return path;
}

export interface Star {
  x: number;
  y: number;
  r: number;
  twinkle: boolean;
  delay: number;
}

export interface SceneGeometry {
  ridges: readonly string[];
  stars: readonly Star[];
  moon: { x: number; y: number; r: number };
}

/** The main scene's seed. Other seeds give a different landscape with the same palette. */
export const DEFAULT_SEED = 1987;

function buildScene(seed: number): SceneGeometry {
  const random = mulberry32(seed * 31 + 42);
  const stars = Array.from({ length: 90 }, () => {
    const r = random() ** 3 * 1.3 + 0.5;
    return {
      x: random() * SCENE_WIDTH,
      y: random() ** 1.4 * 300,
      r,
      twinkle: r > 1.1 && random() < 0.5,
      delay: random() * 4,
    };
  });
  // The main scene keeps its moon right of centre, inside the part that stays visible when the
  // scene is cropped to a tall box. Other seeds move it around the middle of the sky.
  const moon =
    seed === DEFAULT_SEED
      ? { x: 1030, y: 140, r: 22 }
      : { x: 560 + random() * 480, y: 90 + random() * 110, r: 18 + random() * 8 };

  return { ridges: LAYERS.map((spec, i) => buildLayer(spec, i, seed)), stars, moon };
}

const cache = new Map<number, SceneGeometry>();

/** Geometry for a seed, computed once and cached. */
export function sceneGeometry(seed: number = DEFAULT_SEED): SceneGeometry {
  let scene = cache.get(seed);
  if (!scene) {
    scene = buildScene(seed);
    cache.set(seed, scene);
  }
  return scene;
}

/** A stable numeric seed from any string (e.g. a world id), so each world gets its own landscape. */
export function seedFrom(text: string): number {
  let hash = 2166136261;
  for (let i = 0; i < text.length; i++) {
    hash ^= text.charCodeAt(i);
    hash = Math.imul(hash, 16777619);
  }
  return hash >>> 0;
}
