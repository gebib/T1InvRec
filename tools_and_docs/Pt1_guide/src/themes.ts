import type { AccentId } from "./types";

export interface AccentTheme {
  id: AccentId;
  label: string;
  accent: string;
  bar: string;
}

/** Tokyo Night–family accents (popular dark IDE look). Sakura is the only reddish chrome option. */
export const ACCENTS: AccentTheme[] = [
  { id: "tokyo", label: "Tokyo Blue", accent: "#7aa2f7", bar: "#3d59a1" },
  { id: "cyan", label: "Cyan", accent: "#7dcfff", bar: "#2a6a80" },
  { id: "violet", label: "Violet", accent: "#bb9af7", bar: "#5a3d8a" },
  { id: "green", label: "Green", accent: "#9ece6a", bar: "#3d6b2a" },
  { id: "gold", label: "Gold", accent: "#e0af68", bar: "#7a5a28" },
  { id: "sakura", label: "Sakura", accent: "#f7768e", bar: "#7a3040" },
];

const LEGACY: Record<string, AccentId> = {
  crimson: "sakura",
  ember: "gold",
  rose: "sakura",
  wine: "sakura",
  infrared: "sakura",
  copper: "gold",
};

export function accentById(id: string): AccentTheme {
  const mapped = (LEGACY[id] ?? id) as AccentId;
  return ACCENTS.find((a) => a.id === mapped) ?? ACCENTS[0];
}
