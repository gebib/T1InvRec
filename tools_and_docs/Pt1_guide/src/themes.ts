import type { AccentId } from "./types";

export interface AccentTheme {
  id: AccentId;
  label: string;
  accent: string;
  bar: string;
}

/** Graphite / copper chrome — same set as T1EengineImplGuide. */
export const ACCENTS: AccentTheme[] = [
  { id: "copper", label: "Copper", accent: "#c4a574", bar: "#6e5530" },
  { id: "steel", label: "Steel", accent: "#8aa0b8", bar: "#3d4d5e" },
  { id: "ember", label: "Ember", accent: "#d4894a", bar: "#6e4320" },
  { id: "moss", label: "Moss", accent: "#8aaa6a", bar: "#3d5428" },
  { id: "violet", label: "Violet", accent: "#9a86b8", bar: "#4a3d5e" },
  { id: "teal", label: "Teal", accent: "#5aaa9a", bar: "#2a544c" },
];

/** Dull phase tints — same domain palette as T1EengineImplGuide. */
export const PHASE_TINT = {
  foundation: "#7a7468",
  graphics: "#8a5555",
  ecs: "#4d6d8a",
  sim: "#8a7348",
  ui: "#6d558a",
  integrate: "#8a7a40",
  net: "#3d7a68",
  validate: "#4d7878",
} as const;

const LEGACY: Record<string, AccentId> = {
  tokyo: "steel",
  cyan: "teal",
  green: "moss",
  gold: "ember",
  sakura: "ember",
  crimson: "ember",
  rose: "ember",
  wine: "ember",
  infrared: "ember",
  copper: "copper",
};

export function accentById(id: string): AccentTheme {
  const mapped = (LEGACY[id] ?? id) as AccentId;
  return ACCENTS.find((a) => a.id === mapped) ?? ACCENTS[0];
}
