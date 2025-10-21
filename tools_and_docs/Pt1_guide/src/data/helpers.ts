import type { Importance, InfoTable, Phase, SubPhase, Task, TaskKind } from "../types";

export const C: Importance = "critical";
export const H: Importance = "high";
export const N: Importance = "normal";
export const L: Importance = "low";

function item(
  kind: TaskKind,
  id: string,
  text: string,
  importance: Importance = N,
  detail?: string,
): Task {
  return { id, text, importance, kind, detail };
}

/** Absorb a contract note. Tick when you have read it. */
export function read(id: string, text: string, importance: Importance = N, detail?: string): Task {
  return item("read", id, text, importance, detail);
}

/** Verify something already in the repo or already decided. Tick when you checked it. */
export function confirm(
  id: string,
  text: string,
  importance: Importance = N,
  detail?: string,
): Task {
  return item("confirm", id, text, importance, detail);
}

/** Do the work (code, files, art drop, run a command). Tick when it is done. */
export function todo(id: string, text: string, importance: Importance = N, detail?: string): Task {
  return item("todo", id, text, importance, detail);
}

export function sub(
  id: string,
  emoji: string,
  title: string,
  tasks: Task[],
  extra: Partial<Pick<SubPhase, "intro" | "ascii" | "tables">> = {},
): SubPhase {
  return { id, emoji, title, tasks, ...extra };
}

export function tbl(caption: string, headers: string[], rows: string[][]): InfoTable {
  return { caption, headers, rows };
}

export function phaseGateId(phaseId: string): string {
  return `${phaseId}::gate`;
}

export function phaseTaskIds(phase: Phase): string[] {
  return phase.subphases.flatMap((s) => s.tasks.map((t) => t.id));
}

export function allTaskIds(phases: Phase[]): string[] {
  const ids: string[] = [];
  for (const p of phases) {
    ids.push(phaseGateId(p.id));
    for (const s of p.subphases) {
      for (const t of s.tasks) ids.push(t.id);
    }
  }
  return ids;
}
