// Minimal OKLCH colour maths (CSS Color 4 / Björn Ottosson's OKLab), used to turn a
// single brand colour into a full, readable light + dark token set.

export interface Oklch {
  l: number; // 0..1
  c: number; // 0..~0.4
  h: number; // 0..360
}

const clamp01 = (v: number) => Math.min(1, Math.max(0, v));

export function isHexColor(value: string | null | undefined): value is string {
  return !!value && /^#[0-9a-f]{6}$/i.test(value);
}

function hexToSrgb(hex: string): [number, number, number] {
  const n = Number.parseInt(hex.slice(1), 16);
  return [((n >> 16) & 255) / 255, ((n >> 8) & 255) / 255, (n & 255) / 255];
}

const toLinear = (c: number) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4);
const toGamma = (c: number) => (c <= 0.0031308 ? 12.92 * c : 1.055 * c ** (1 / 2.4) - 0.055);

export function hexToOklch(hex: string): Oklch {
  const [r, g, b] = hexToSrgb(hex).map(toLinear) as [number, number, number];
  const l = Math.cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
  const m = Math.cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
  const s = Math.cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
  const L = 0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s;
  const A = 1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s;
  const B = 0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s;
  const h = (Math.atan2(B, A) * 180) / Math.PI;
  return { l: L, c: Math.hypot(A, B), h: (h + 360) % 360 };
}

/** OKLCH -> sRGB (0..1), clipped to the sRGB gamut. */
export function oklchToSrgb({ l, c, h }: Oklch): [number, number, number] {
  const rad = (h * Math.PI) / 180;
  const A = c * Math.cos(rad);
  const B = c * Math.sin(rad);
  const l_ = (l + 0.3963377774 * A + 0.2158037573 * B) ** 3;
  const m_ = (l - 0.1055613458 * A - 0.0638541728 * B) ** 3;
  const s_ = (l - 0.0894841775 * A - 1.291485548 * B) ** 3;
  const r = 4.0767416621 * l_ - 3.3077115913 * m_ + 0.2309699292 * s_;
  const g = -1.2684380046 * l_ + 2.6097574011 * m_ - 0.3413193965 * s_;
  const b = -0.0041960863 * l_ - 0.7034186147 * m_ + 1.707614701 * s_;
  return [toGamma(clamp01(r)), toGamma(clamp01(g)), toGamma(clamp01(b))];
}

/** WCAG relative luminance of an sRGB colour (0..1 channels). */
function luminance([r, g, b]: [number, number, number]): number {
  return 0.2126 * toLinear(r) + 0.7152 * toLinear(g) + 0.0722 * toLinear(b);
}

export function contrastRatio(a: Oklch, b: Oklch): number {
  const la = luminance(oklchToSrgb(a));
  const lb = luminance(oklchToSrgb(b));
  return (Math.max(la, lb) + 0.05) / (Math.min(la, lb) + 0.05);
}

export function css({ l, c, h }: Oklch, alpha?: number): string {
  const body = `${l.toFixed(3)} ${c.toFixed(3)} ${h.toFixed(1)}`;
  return alpha === undefined ? `oklch(${body})` : `oklch(${body} / ${alpha})`;
}

/**
 * Moves lightness until the colour reaches `target` contrast against `against`
 * (darker when `direction` is -1, lighter when +1). Hue and chroma are kept.
 */
export function ensureContrast(
  color: Oklch,
  against: Oklch,
  target: number,
  direction: -1 | 1,
): Oklch {
  let next = { ...color };
  for (let i = 0; i < 60 && contrastRatio(next, against) < target; i++) {
    const l = next.l + direction * 0.01;
    if (l <= 0.05 || l >= 0.98) break;
    next = { ...next, l };
  }
  return next;
}

export const WHITE: Oklch = { l: 1, c: 0, h: 0 };
