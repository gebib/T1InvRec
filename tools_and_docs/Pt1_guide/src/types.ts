export type Importance = "critical" | "high" | "normal" | "low";

/** How the row is used in the guide. Tick after you did that kind of work. */
export type TaskKind = "read" | "confirm" | "todo";

export type AccentId = "tokyo" | "cyan" | "violet" | "green" | "sakura" | "gold";

export interface Task {
  id: string;
  /** One-line title shown next to the checkbox. */
  text: string;
  importance: Importance;
  /** read = absorb the note; confirm = verify a fact; todo = do the work. */
  kind: TaskKind;
  /** Extra how-to for a software engineer who is not a game-dev specialist. No code. */
  detail?: string;
}

export interface InfoTable {
  caption?: string;
  headers: string[];
  rows: string[][];
}

export interface SubPhase {
  id: string;
  title: string;
  emoji: string;
  intro?: string;
  ascii?: string;
  tables?: InfoTable[];
  tasks: Task[];
}

export interface Phase {
  id: string;
  num: string;
  title: string;
  emoji: string;
  accent: string;
  summary: string;
  exitCriteria: string[];
  subphases: SubPhase[];
}

export interface GuideSettings {
  accent: AccentId;
  textScale: number;
}

export const TEXT_SCALES = [0.85, 1, 1.15, 1.3] as const;
