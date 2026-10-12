import type { GuideSettings } from "./types";
import { accentById } from "./themes";

const LEGACY_PROGRESS_KEY = "t1invrec.pt1_guide.progress.v1";
const LEGACY_SETTINGS_KEY = "t1invrec.pt1_guide.settings.v1";
const SNAPSHOT_KEY = "t1invrec.pt1_guide.snapshot.v2";

export type ProgressMap = Record<string, boolean>;

export interface UiState {
  settingsOpen: boolean;
  activeId: string;
  windowScrollX: number;
  windowScrollY: number;
  sidebarScrollTop: number;
  focusId: string;
  extraScroll: Record<string, { l: number; t: number }>;
}

export interface GuideSnapshot {
  version: 2;
  savedAt: string;
  progress: ProgressMap;
  settings: GuideSettings;
  ui: UiState;
}

const DEFAULT_SETTINGS: GuideSettings = { accent: "copper", textScale: 1 };

const DEFAULT_UI: UiState = {
  settingsOpen: false,
  activeId: "pt00",
  windowScrollX: 0,
  windowScrollY: 0,
  sidebarScrollTop: 0,
  focusId: "",
  extraScroll: {},
};

function asProgress(value: unknown): ProgressMap {
  if (!value || typeof value !== "object") return {};
  return value as ProgressMap;
}

function asSettings(value: unknown): GuideSettings {
  const parsed = (value ?? {}) as Partial<GuideSettings>;
  return {
    accent: accentById(parsed.accent ?? "copper").id,
    textScale: typeof parsed.textScale === "number" ? parsed.textScale : 1,
  };
}

function asUi(value: unknown): UiState {
  const parsed = (value ?? {}) as Partial<UiState>;
  return {
    settingsOpen: !!parsed.settingsOpen,
    activeId: typeof parsed.activeId === "string" ? parsed.activeId : DEFAULT_UI.activeId,
    windowScrollX: Number(parsed.windowScrollX) || 0,
    windowScrollY: Number(parsed.windowScrollY) || 0,
    sidebarScrollTop: Number(parsed.sidebarScrollTop) || 0,
    focusId: typeof parsed.focusId === "string" ? parsed.focusId : "",
    extraScroll: asExtraScroll(parsed.extraScroll),
  };
}

function asExtraScroll(value: unknown): Record<string, { l: number; t: number }> {
  if (!value || typeof value !== "object") return {};
  const out: Record<string, { l: number; t: number }> = {};
  for (const [key, entry] of Object.entries(value as Record<string, { l?: number; t?: number }>)) {
    out[key] = { l: Number(entry?.l) || 0, t: Number(entry?.t) || 0 };
  }
  return out;
}

export function defaultSnapshot(): GuideSnapshot {
  return {
    version: 2,
    savedAt: "",
    progress: {},
    settings: DEFAULT_SETTINGS,
    ui: { ...DEFAULT_UI },
  };
}

export function loadSnapshot(): GuideSnapshot {
  try {
    const raw = localStorage.getItem(SNAPSHOT_KEY);
    if (raw) {
      const parsed = JSON.parse(raw) as Partial<GuideSnapshot>;
      return {
        version: 2,
        savedAt: typeof parsed.savedAt === "string" ? parsed.savedAt : "",
        progress: asProgress(parsed.progress),
        settings: asSettings(parsed.settings),
        ui: asUi(parsed.ui),
      };
    }
  } catch {
    /* fall through to legacy keys */
  }

  return {
    version: 2,
    savedAt: "",
    progress: loadLegacyProgress(),
    settings: loadLegacySettings(),
    ui: { ...DEFAULT_UI },
  };
}

function loadLegacyProgress(): ProgressMap {
  try {
    return asProgress(JSON.parse(localStorage.getItem(LEGACY_PROGRESS_KEY) ?? "null"));
  } catch {
    return {};
  }
}

function loadLegacySettings(): GuideSettings {
  try {
    return asSettings(JSON.parse(localStorage.getItem(LEGACY_SETTINGS_KEY) ?? "null"));
  } catch {
    return DEFAULT_SETTINGS;
  }
}

export function saveSnapshot(snapshot: Omit<GuideSnapshot, "version" | "savedAt">): void {
  const payload: GuideSnapshot = {
    version: 2,
    savedAt: new Date().toISOString(),
    progress: snapshot.progress,
    settings: snapshot.settings,
    ui: snapshot.ui,
  };
  try {
    localStorage.setItem(SNAPSHOT_KEY, JSON.stringify(payload));
  } catch {
    /* private mode / quota — keep the session usable */
  }
}

export function exportProgressPayload(snapshot: Omit<GuideSnapshot, "version" | "savedAt">): string {
  return JSON.stringify(
    {
      version: 2,
      exportedAt: new Date().toISOString(),
      progress: snapshot.progress,
      settings: snapshot.settings,
      ui: snapshot.ui,
    },
    null,
    2,
  );
}

export function importProgressPayload(json: string): GuideSnapshot {
  const parsed = JSON.parse(json) as Partial<GuideSnapshot> & { progress?: ProgressMap };
  if (!parsed.progress || typeof parsed.progress !== "object") {
    throw new Error("No progress object in file.");
  }
  return {
    version: 2,
    savedAt: "",
    progress: asProgress(parsed.progress),
    settings: asSettings(parsed.settings),
    ui: asUi(parsed.ui),
  };
}

function currentFocusId(): string {
  const el = document.activeElement;
  return el instanceof HTMLElement && el.id ? el.id : "";
}

function captureExtraScroll(): Record<string, { l: number; t: number }> {
  const out: Record<string, { l: number; t: number }> = {};
  document.querySelectorAll<HTMLElement>("[data-persist-scroll]").forEach((el, i) => {
    const key = el.dataset.persistScroll || `el${i}`;
    if (el.scrollLeft || el.scrollTop) out[key] = { l: el.scrollLeft, t: el.scrollTop };
  });
  return out;
}

function restoreExtraScroll(extra: Record<string, { l: number; t: number }>): void {
  for (const [key, pos] of Object.entries(extra)) {
    const el = document.querySelector<HTMLElement>(`[data-persist-scroll="${key}"]`);
    if (el) {
      el.scrollLeft = pos.l;
      el.scrollTop = pos.t;
    }
  }
}

export function captureUi(partial: Pick<UiState, "settingsOpen" | "activeId">, sidebar: HTMLElement | null): UiState {
  return {
    settingsOpen: partial.settingsOpen,
    activeId: partial.activeId,
    windowScrollX: window.scrollX || document.documentElement.scrollLeft || 0,
    windowScrollY: window.scrollY || document.documentElement.scrollTop || 0,
    sidebarScrollTop: sidebar?.scrollTop ?? 0,
    focusId: currentFocusId(),
    extraScroll: captureExtraScroll(),
  };
}

export function restoreUi(ui: UiState, sidebar: HTMLElement | null): void {
  window.scrollTo(ui.windowScrollX, ui.windowScrollY);
  if (sidebar) sidebar.scrollTop = ui.sidebarScrollTop;
  restoreExtraScroll(ui.extraScroll);
  if (ui.focusId) {
    document.getElementById(ui.focusId)?.focus({ preventScroll: true });
  }
}
