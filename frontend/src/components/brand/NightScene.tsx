import { useId } from 'react';

import { cn } from '@/lib/cn';

import {
  DEFAULT_SEED,
  RIDGES_TOP,
  SCENE_HEIGHT,
  SCENE_WIDTH,
  sceneGeometry,
} from './night-scene-geometry';

const RIDGE_FILLS = [
  'var(--color-scene-ridge-1)',
  'var(--color-scene-ridge-2)',
  'var(--color-scene-ridge-3)',
  'var(--color-scene-ridge-4)',
  'var(--color-scene-ridge-5)',
];

interface NightSceneProps {
  /**
   * `sky`: full scene with the dusk sky, stars and moon (auth pages, hero).
   * `ridges`: mountains only, on a transparent sky, so the page above becomes the sky (footer).
   */
  variant?: 'sky' | 'ridges';
  /** Different seeds draw different landscapes (e.g. one per world). */
  seed?: number;
  /** Turns off the twinkling stars (small scenes, lists). */
  still?: boolean;
  className?: string;
}

/** Decorative mountain landscape at night. Scales to cover its box, anchored at the bottom. */
export function NightScene({
  variant = 'sky',
  seed = DEFAULT_SEED,
  still = false,
  className,
}: NightSceneProps) {
  const { ridges: ridgePaths, stars, moon } = sceneGeometry(seed);
  const id = useId();
  const skyId = `${id}-sky`;
  const glowId = `${id}-glow`;
  const haloId = `${id}-halo`;
  const mistId = `${id}-mist`;
  const withSky = variant === 'sky';
  // The ridges band skips the tall far mountains and shows only the lower part of the scene, at
  // its natural aspect ratio (so it never gets cropped flat at the top).
  const viewBox = withSky
    ? `0 0 ${SCENE_WIDTH} ${SCENE_HEIGHT}`
    : `0 ${RIDGES_TOP} ${SCENE_WIDTH} ${SCENE_HEIGHT - RIDGES_TOP}`;
  const ridges = withSky ? ridgePaths : ridgePaths.slice(1);
  const ridgeOffset = withSky ? 0 : 1;

  return (
    <svg
      aria-hidden="true"
      focusable="false"
      viewBox={viewBox}
      preserveAspectRatio="xMidYMax slice"
      className={cn('block', className)}
    >
      <defs>
        <linearGradient id={skyId} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="var(--color-scene-sky-top)" />
          <stop offset="0.36" stopColor="var(--color-scene-sky-mid)" />
          <stop offset="0.56" stopColor="var(--color-scene-sky-low)" />
          <stop offset="0.67" stopColor="var(--color-scene-horizon)" />
          <stop offset="0.76" stopColor="var(--color-scene-glow)" />
        </linearGradient>
        <linearGradient id={glowId} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="var(--color-scene-sky-low)" stopOpacity="0" />
          <stop offset="0.35" stopColor="var(--color-scene-sky-low)" stopOpacity="0.3" />
          <stop offset="0.6" stopColor="var(--color-scene-horizon)" stopOpacity="0.3" />
        </linearGradient>
        <radialGradient id={haloId}>
          <stop offset="0" stopColor="var(--color-scene-moon)" stopOpacity="0.35" />
          <stop offset="1" stopColor="var(--color-scene-moon)" stopOpacity="0" />
        </radialGradient>
        <linearGradient id={mistId} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="var(--color-scene-horizon)" stopOpacity="0" />
          <stop offset="0.5" stopColor="var(--color-scene-horizon)" stopOpacity="0.16" />
          <stop offset="1" stopColor="var(--color-scene-horizon)" stopOpacity="0" />
        </linearGradient>
      </defs>

      {withSky ? (
        <rect width={SCENE_WIDTH} height={SCENE_HEIGHT} fill={`url(#${skyId})`} />
      ) : (
        <rect
          y={RIDGES_TOP}
          width={SCENE_WIDTH}
          height={SCENE_HEIGHT - RIDGES_TOP}
          fill={`url(#${glowId})`}
        />
      )}

      {withSky && (
        <g>
          {stars.map((star, i) => (
            <circle
              key={i}
              cx={star.x}
              cy={star.y}
              r={star.r}
              fill="var(--color-scene-star)"
              opacity={0.5 + star.r * 0.3}
              className={star.twinkle && !still ? 'animate-twinkle' : undefined}
              style={star.twinkle && !still ? { animationDelay: `${star.delay}s` } : undefined}
            />
          ))}
          {/* On narrow screens the sky is cropped to its middle, so the moon moves in a little. */}
          <g className="max-md:-translate-x-24">
            <circle cx={moon.x} cy={moon.y} r={moon.r * 4} fill={`url(#${haloId})`} />
            <circle cx={moon.x} cy={moon.y} r={moon.r} fill="var(--color-scene-moon)" />
          </g>
        </g>
      )}

      {ridges.map((d, i) => {
        const layer = i + ridgeOffset;
        return (
          <g key={layer}>
            {layer === 2 && (
              <rect y="370" width={SCENE_WIDTH} height="90" fill={`url(#${mistId})`} />
            )}
            <path d={d} fill={RIDGE_FILLS[layer]} />
          </g>
        );
      })}
    </svg>
  );
}
