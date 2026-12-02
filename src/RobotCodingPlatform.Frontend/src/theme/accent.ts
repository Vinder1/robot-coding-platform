export interface AccentPalette {
  accent: string;
  strong: string;
  text: string;
  contrast: string;
  soft: string;
  highlight: string;
  selected: string;
  border: string;
  softButton: string;
  softButtonHover: string;
  visited: string;
  goal: string;
  visitedBorder: string;
  muted: string;
  mid: string;
}

export interface AccentPreset {
  name: string;
  value: string;
}

export const DEFAULT_ACCENT = '#4b5563';
export const ACCENT_STORAGE_KEY = 'rcp-accent-color';

export const ACCENT_PRESETS: AccentPreset[] = [
  { name: 'Графит', value: '#4b5563' },
  { name: 'Синий', value: '#2563eb' },
  { name: 'Зелёный', value: '#047857' },
  { name: 'Бирюзовый', value: '#0f766e' },
  { name: 'Фиолетовый', value: '#6d28d9' },
  { name: 'Терракотовый', value: '#b45309' },
];

const DEFAULT_PALETTE: AccentPalette = {
  accent: '#4b5563',
  strong: '#374151',
  text: '#4b5563',
  contrast: '#ffffff',
  soft: '#f3f4f6',
  highlight: '#f1f2f4',
  selected: '#e5e7eb',
  border: '#d6d9de',
  softButton: '#d1d5db',
  softButtonHover: '#bfc5cd',
  visited: '#eceef1',
  goal: '#d9dce1',
  visitedBorder: '#adb3bc',
  muted: '#9ca3af',
  mid: '#6b7280',
};

const CSS_VARIABLES: Record<keyof AccentPalette, string> = {
  accent: '--accent',
  strong: '--accent-strong',
  text: '--accent-text',
  contrast: '--accent-contrast',
  soft: '--accent-soft',
  highlight: '--accent-highlight',
  selected: '--accent-selected',
  border: '--accent-border',
  softButton: '--accent-soft-button',
  softButtonHover: '--accent-soft-button-hover',
  visited: '--accent-visited',
  goal: '--accent-goal',
  visitedBorder: '--accent-visited-border',
  muted: '--accent-muted',
  mid: '--accent-mid',
};

interface Rgb {
  r: number;
  g: number;
  b: number;
}

function normalizeHex(input: string): string | null {
  const value = input.trim().toLowerCase();

  if (/^#[0-9a-f]{6}$/.test(value)) {
    return value;
  }

  if (/^[0-9a-f]{6}$/.test(value)) {
    return `#${value}`;
  }

  if (/^#[0-9a-f]{3}$/.test(value)) {
    return `#${value[1]}${value[1]}${value[2]}${value[2]}${value[3]}${value[3]}`;
  }

  return null;
}

function hexToRgb(hex: string): Rgb {
  const normalized = normalizeHex(hex) ?? DEFAULT_ACCENT;

  return {
    r: Number.parseInt(normalized.slice(1, 3), 16),
    g: Number.parseInt(normalized.slice(3, 5), 16),
    b: Number.parseInt(normalized.slice(5, 7), 16),
  };
}

function channelToHex(channel: number): string {
  return Math.round(Math.min(255, Math.max(0, channel)))
    .toString(16)
    .padStart(2, '0');
}

function rgbToHex({ r, g, b }: Rgb): string {
  return `#${channelToHex(r)}${channelToHex(g)}${channelToHex(b)}`;
}

/** Смешивает цвет с target: amount = 0 — исходный, 1 — target. */
function mix(hex: string, target: string, amount: number): string {
  const from = hexToRgb(hex);
  const to = hexToRgb(target);

  return rgbToHex({
    r: from.r + (to.r - from.r) * amount,
    g: from.g + (to.g - from.g) * amount,
    b: from.b + (to.b - from.b) * amount,
  });
}

function relativeLuminance(hex: string): number {
  const { r, g, b } = hexToRgb(hex);
  const channels = [r, g, b].map((channel) => {
    const normalized = channel / 255;
    return normalized <= 0.03928
      ? normalized / 12.92
      : Math.pow((normalized + 0.055) / 1.055, 2.4);
  });

  return 0.2126 * channels[0]! + 0.7152 * channels[1]! + 0.0722 * channels[2]!;
}

function contrastRatio(first: string, second: string): number {
  const a = relativeLuminance(first);
  const b = relativeLuminance(second);
  const lighter = Math.max(a, b);
  const darker = Math.min(a, b);

  return (lighter + 0.05) / (darker + 0.05);
}

/** Делает цвет читаемым на белом фоне. */
function ensureTextContrast(hex: string): string {
  if (contrastRatio(hex, '#ffffff') >= 4.5) {
    return hex;
  }

  for (let step = 1; step <= 10; step++) {
    const candidate = mix(hex, '#111827', step / 10);
    if (contrastRatio(candidate, '#ffffff') >= 4.5) {
      return candidate;
    }
  }

  return '#111827';
}

/** Выбирает цвет текста, который лучше читается на акцентном фоне. */
function pickContrastText(hex: string): string {
  const onWhite = contrastRatio(hex, '#ffffff');
  const onDark = contrastRatio(hex, '#111827');

  return onWhite >= onDark ? '#ffffff' : '#111827';
}

function buildPalette(hex: string): AccentPalette {
  return {
    accent: hex,
    strong: mix(hex, '#111827', 0.18),
    text: ensureTextContrast(hex),
    contrast: pickContrastText(hex),
    soft: mix(hex, '#ffffff', 0.92),
    highlight: mix(hex, '#ffffff', 0.88),
    selected: mix(hex, '#ffffff', 0.8),
    border: mix(hex, '#ffffff', 0.72),
    softButton: mix(hex, '#ffffff', 0.75),
    softButtonHover: mix(hex, '#ffffff', 0.65),
    visited: mix(hex, '#ffffff', 0.92),
    goal: mix(hex, '#ffffff', 0.8),
    visitedBorder: mix(hex, '#ffffff', 0.52),
    muted: mix(hex, '#ffffff', 0.45),
    mid: mix(hex, '#ffffff', 0.28),
  };
}

function applyPalette(palette: AccentPalette) {
  const root = document.documentElement;

  (Object.keys(CSS_VARIABLES) as Array<keyof AccentPalette>).forEach((key) => {
    root.style.setProperty(CSS_VARIABLES[key], palette[key]);
  });
}

export function applyAccentColor(color: string): string {
  const hex = normalizeHex(color) ?? DEFAULT_ACCENT;
  const palette = hex === DEFAULT_ACCENT ? DEFAULT_PALETTE : buildPalette(hex);

  applyPalette(palette);
  return hex;
}

export function getStoredAccentColor(): string {
  try {
    return normalizeHex(localStorage.getItem(ACCENT_STORAGE_KEY) ?? '') ?? DEFAULT_ACCENT;
  } catch {
    return DEFAULT_ACCENT;
  }
}

export function saveAccentColor(color: string): string {
  const hex = applyAccentColor(color);

  try {
    localStorage.setItem(ACCENT_STORAGE_KEY, hex);
  } catch {
    // localStorage может быть недоступен — цвет всё равно применится на текущей странице.
  }

  return hex;
}

export function resetAccentColor(): string {
  try {
    localStorage.removeItem(ACCENT_STORAGE_KEY);
  } catch {
    // ignore
  }

  return applyAccentColor(DEFAULT_ACCENT);
}

export function applyStoredAccentColor(): string {
  return applyAccentColor(getStoredAccentColor());
}
