import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import { PHASES, phaseGateId, phaseTaskIds } from "./data/roadmap";
import {
  captureUi,
  exportProgressPayload,
  importProgressPayload,
  loadSnapshot,
  restoreUi,
  saveSnapshot,
  type ProgressMap,
} from "./storage";
import { ACCENTS, accentById } from "./themes";
import type { GuideSettings, Phase, Task, TaskKind } from "./types";
import { TEXT_SCALES } from "./types";

const initial = loadSnapshot();

export function App() {
  const [progress, setProgress] = useState<ProgressMap>(() => initial.progress);
  const [settings, setSettings] = useState<GuideSettings>(() => initial.settings);
  const [settingsOpen, setSettingsOpen] = useState(() => initial.ui.settingsOpen);
  const [activeId, setActiveId] = useState(() => initial.ui.activeId);
  const fileRef = useRef<HTMLInputElement>(null);
  const sidebarRef = useRef<HTMLElement>(null);
  const liveRef = useRef({ progress, settings, settingsOpen, activeId });
  liveRef.current = { progress, settings, settingsOpen, activeId };
  const persistTimer = useRef(0);
  const hydrated = useRef(false);

  const persistNow = useCallback(() => {
    const live = liveRef.current;
    saveSnapshot({
      progress: live.progress,
      settings: live.settings,
      ui: captureUi(
        { settingsOpen: live.settingsOpen, activeId: live.activeId },
        sidebarRef.current,
      ),
    });
  }, []);

  const persistSoon = useCallback(() => {
    window.clearTimeout(persistTimer.current);
    persistTimer.current = window.setTimeout(persistNow, 80);
  }, [persistNow]);

  useLayoutEffect(() => {
    if ("scrollRestoration" in history) history.scrollRestoration = "manual";
    restoreUi(initial.ui, sidebarRef.current);
    const again = () => restoreUi(initial.ui, sidebarRef.current);
    requestAnimationFrame(() => {
      again();
      requestAnimationFrame(() => {
        again();
        hydrated.current = true;
        persistNow();
      });
    });
  }, [persistNow]);

  useEffect(() => {
    const theme = accentById(settings.accent);
    const root = document.documentElement;
    root.style.setProperty("--accent", theme.accent);
    root.style.setProperty("--accent-dim", theme.bar);
    root.style.setProperty("--scale", String(settings.textScale));
  }, [settings]);

  useEffect(() => {
    if (!hydrated.current) return;
    persistNow();
  }, [progress, settings, settingsOpen, activeId, persistNow]);

  useEffect(() => {
    const onScroll = () => persistSoon();
    const flush = () => persistNow();
    const onHidden = () => {
      if (document.visibilityState === "hidden") flush();
    };
    window.addEventListener("scroll", onScroll, { passive: true });
    const side = sidebarRef.current;
    side?.addEventListener("scroll", onScroll, { passive: true });
    const extras = Array.from(document.querySelectorAll<HTMLElement>("[data-persist-scroll]"));
    for (const el of extras) el.addEventListener("scroll", onScroll, { passive: true });
    document.addEventListener("focusin", persistSoon);
    window.addEventListener("pagehide", flush);
    window.addEventListener("beforeunload", flush);
    document.addEventListener("visibilitychange", onHidden);
    return () => {
      window.clearTimeout(persistTimer.current);
      window.removeEventListener("scroll", onScroll);
      side?.removeEventListener("scroll", onScroll);
      for (const el of extras) el.removeEventListener("scroll", onScroll);
      document.removeEventListener("focusin", persistSoon);
      window.removeEventListener("pagehide", flush);
      window.removeEventListener("beforeunload", flush);
      document.removeEventListener("visibilitychange", onHidden);
    };
  }, [persistNow, persistSoon]);

  useEffect(() => {
    const ids = [...PHASES.map((p) => p.id), ...PHASES.flatMap((p) => p.subphases.map((s) => s.id))];
    const obs = new IntersectionObserver(
      (entries) => {
        const vis = entries.filter((e) => e.isIntersecting).sort((a, b) => b.intersectionRatio - a.intersectionRatio)[0];
        if (vis?.target.id) setActiveId(vis.target.id);
      },
      { rootMargin: "-20% 0px -65% 0px", threshold: [0, 0.2, 0.6] },
    );
    for (const id of ids) {
      const el = document.getElementById(id);
      if (el) obs.observe(el);
    }
    return () => obs.disconnect();
  }, []);

  const stats = useMemo(() => {
    let read = 0;
    let readDone = 0;
    let confirm = 0;
    let confirmDone = 0;
    let todo = 0;
    let todoDone = 0;
    let gates = 0;
    let gatesDone = 0;
    for (const p of PHASES) {
      gates += 1;
      if (progress[phaseGateId(p.id)]) gatesDone += 1;
      for (const s of p.subphases) {
        for (const t of s.tasks) {
          if (t.kind === "todo") {
            todo += 1;
            if (progress[t.id]) todoDone += 1;
          } else if (t.kind === "confirm") {
            confirm += 1;
            if (progress[t.id]) confirmDone += 1;
          } else {
            read += 1;
            if (progress[t.id]) readDone += 1;
          }
        }
      }
    }
    const total = read + confirm + todo + gates;
    const done = readDone + confirmDone + todoDone + gatesDone;
    const pct = total === 0 ? 0 : Math.round((done / total) * 100);
    return {
      read,
      readDone,
      confirm,
      confirmDone,
      todo,
      todoDone,
      gates,
      gatesDone,
      pct,
    };
  }, [progress]);

  const toggle = useCallback((id: string) => {
    setProgress((prev) => ({ ...prev, [id]: !prev[id] }));
  }, []);

  const jump = (id: string) => {
    setActiveId(id);
    document.getElementById(id)?.scrollIntoView({ behavior: "smooth", block: "start" });
    requestAnimationFrame(() => {
      document.querySelector(`[data-nav="${id}"]`)?.scrollIntoView({ block: "nearest" });
    });
    persistSoon();
  };

  const onExport = () => {
    persistNow();
    const live = liveRef.current;
    const blob = new Blob(
      [
        exportProgressPayload({
          progress: live.progress,
          settings: live.settings,
          ui: captureUi(
            { settingsOpen: live.settingsOpen, activeId: live.activeId },
            sidebarRef.current,
          ),
        }),
      ],
      { type: "application/json" },
    );
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = "pt1-guide-state.json";
    a.click();
    URL.revokeObjectURL(url);
  };

  const onImport = async (file: File) => {
    const text = await file.text();
    const payload = importProgressPayload(text);
    setProgress(payload.progress);
    setSettings(payload.settings);
    setSettingsOpen(payload.ui.settingsOpen);
    setActiveId(payload.ui.activeId);
    requestAnimationFrame(() => {
      restoreUi(payload.ui, sidebarRef.current);
      persistNow();
    });
  };

  const onReset = () => {
    if (confirm("Clear all checkboxes in this browser? Scroll and settings are kept.")) setProgress({});
  };

  return (
    <div className="app">
      <header className="topbar">
        <div className="brand">
          <div className="brand-title">Pt1_guide</div>
          <div className="brand-sub">T1InvRec · Prototype 1 · a3_patch_and_feature</div>
        </div>
        <div className="progress-wrap">
          <div className="progress-meta">
            <span>PROGRESS {stats.pct}%</span>
            <span>
              read {stats.readDone}/{stats.read} · confirm {stats.confirmDone}/{stats.confirm} · do{" "}
              {stats.todoDone}/{stats.todo} · gates {stats.gatesDone}/{stats.gates}
            </span>
          </div>
          <div className="progress-track" aria-label="Overall progress">
            <div className="progress-fill" style={{ width: `${stats.pct}%` }} />
          </div>
        </div>
        <div className="top-actions">
          <button id="btn-export" type="button" onClick={onExport}>
            Export
          </button>
          <button id="btn-import" type="button" onClick={() => fileRef.current?.click()}>
            Import
          </button>
          <button id="btn-settings" type="button" onClick={() => setSettingsOpen(true)}>
            Settings
          </button>
        </div>
        <input
          ref={fileRef}
          type="file"
          accept="application/json"
          hidden
          onChange={(e) => {
            const f = e.target.files?.[0];
            if (f) void onImport(f);
            e.target.value = "";
          }}
        />
      </header>

      <div className="layout">
        <nav ref={sidebarRef} className="sidebar" aria-label="Phases">
          <div className="side-label">Phases</div>
          {PHASES.map((p) => {
            const gated = !!progress[phaseGateId(p.id)];
            const done = phaseTaskIds(p).filter((id) => progress[id]).length;
            const all = phaseTaskIds(p).length;
            const phaseActive = activeId === p.id || p.subphases.some((s) => s.id === activeId);
            return (
              <div key={p.id} className="side-group" style={{ ["--phase" as string]: p.accent }}>
                <button
                  type="button"
                  id={`nav-${p.id}`}
                  data-nav={p.id}
                  className={`side-phase${phaseActive ? " active" : ""}`}
                  onClick={() => jump(p.id)}
                >
                  <span className="side-num">{p.num}</span>
                  <span className="side-phase-title">
                    {p.emoji} {p.title}
                    {gated ? <span className="side-check"> ✓</span> : null}
                  </span>
                  <span className="side-count">
                    {done}/{all}
                  </span>
                </button>
                <div className="side-subs">
                  {p.subphases.map((s) => (
                    <button
                      key={s.id}
                      type="button"
                      id={`nav-${s.id}`}
                      data-nav={s.id}
                      className={`side-sub${activeId === s.id ? " active" : ""}`}
                      onClick={() => jump(s.id)}
                    >
                      <span />
                      <span>
                        {s.emoji} {s.title}
                      </span>
                    </button>
                  ))}
                </div>
              </div>
            );
          })}
        </nav>

        <main className="main">
          <section className="hero">
            <h1>Prototype 1 roadmap — T1InvRec</h1>
            <p>
              Chronological implementation guide. Daily game work is <strong>a3_patch_and_feature</strong>. This web app is the
              Prototype 1 contract (scope, assets, decisions, and every coding / non-coding task). GDD a5 is
              full production — not the daily order. Agree PT-00, verify PT-01, then implement from PT-02.
            </p>
            <p>
              Each sub-phase splits <strong>Read / confirm</strong> (absorb the note or verify a fact) from{" "}
              <strong>Do this</strong> (write code, drop files, run a command). Tick as you go. This browser
              stores checkboxes, settings, open panels, focus, and exact scroll in localStorage (survives
              restart). Export in the top bar is a backup file.
            </p>
            <p>
              Studio HTTP is <code>tools_and_docs/T1_Infrastructure</code> (same git, not the game). Tick the{" "}
              <span className="pill critical">red phase gate</span> only when that phase&apos;s exit criteria
              are honestly true. PT-00–PT-18 is the systems slice (keep those checks). PT-19–PT-21 prove
              logistics fun, readability, lockstep under load, and a measured scale ladder. After that,
              leftover is atlas polish, remaining catalog/missions, remap, real Steam, 8k @ 60 FPS polish,
              CGI — not missing systems. Playable target is 8,000 at 60 FPS; hard cap is 10,000
              (ADR 0004; debug max_unit_limit_10k, default on).
            </p>
            <div className="legend">
              <span className="pill kind-read">■ READ</span>
              <span className="pill kind-confirm">■ CONFIRM</span>
              <span className="pill kind-todo">■ DO THIS</span>
              <span className="pill critical">■ CRITICAL</span>
              <span className="pill high">■ high</span>
              <span className="pill normal">■ normal</span>
              <span className="pill low">■ low / later-shaped</span>
            </div>
          </section>

          {PHASES.map((phase) => (
            <PhaseBlock key={phase.id} phase={phase} progress={progress} onToggle={toggle} />
          ))}
        </main>
      </div>

      {settingsOpen ? (
        <div className="modal-back" onClick={() => setSettingsOpen(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h2>Settings</h2>
            <div className="row">
              Graphite theme. Chrome accent only — phase tints and importance colors stay fixed.
              <div className="accents">
                {ACCENTS.map((a) => (
                  <button
                    id={`accent-${a.id}`}
                    key={a.id}
                    type="button"
                    title={a.label}
                    className={`swatch${settings.accent === a.id ? " on" : ""}`}
                    style={{ background: a.accent }}
                    onClick={() => setSettings((s) => ({ ...s, accent: a.id }))}
                  />
                ))}
              </div>
            </div>
            <div className="row">
              Text size{" "}
              <select
                id="sel-text-scale"
                value={settings.textScale}
                onChange={(e) => setSettings((s) => ({ ...s, textScale: Number(e.target.value) }))}
              >
                {TEXT_SCALES.map((n) => (
                  <option key={n} value={n}>
                    {Math.round(n * 100)}%
                  </option>
                ))}
              </select>
            </div>
            <div className="row">
              This browser remembers checkboxes, settings, open panels, focus, and exact scroll position across restarts. Export is a full backup file.
            </div>
            <div className="modal-actions">
              <button id="btn-reset-checkboxes" type="button" onClick={onReset}>
                Reset checkboxes
              </button>
              <button id="btn-settings-close" type="button" onClick={() => setSettingsOpen(false)}>
                Close
              </button>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  );
}

function PhaseBlock({
  phase,
  progress,
  onToggle,
}: {
  phase: Phase;
  progress: ProgressMap;
  onToggle: (id: string) => void;
}) {
  const gate = phaseGateId(phase.id);
  const done = phaseTaskIds(phase).filter((id) => progress[id]).length;
  const all = phaseTaskIds(phase).length;
  return (
    <section id={phase.id} style={{ ["--phase" as string]: phase.accent }}>
      <div className="phase-rule" aria-hidden="true">
        <span className="phase-rule-mark">◆ {phase.num} START</span>
        <span className="phase-rule-line" />
        <span className="phase-rule-mark">◆</span>
      </div>
      <div className="phase">
        <div className="phase-head">
          <div className="title-bar">
            <h2>
              {phase.emoji} {phase.num} — {phase.title}
            </h2>
          </div>
          <p className="phase-summary">{phase.summary}</p>
        </div>
        <div className="exit">
          <h3>Exit criteria</h3>
          <ul>
            {phase.exitCriteria.map((c) => (
              <li key={c}>{c}</li>
            ))}
          </ul>
          <div className="hint">
            Sub-tasks {done}/{all}
          </div>
        </div>

        {phase.subphases.map((s) => (
          <article key={s.id} className="subphase" id={s.id}>
            <div className="sub-title-bar">
              <h3>
                {s.emoji} {s.title}
              </h3>
            </div>
            {s.intro ? <p className="intro">{s.intro}</p> : null}
            {s.ascii ? <pre className="ascii">{s.ascii}</pre> : null}
            {s.tables?.map((tbl, ti) => (
              <div key={tbl.caption ?? tbl.headers.join()} className="table-wrap" data-persist-scroll={`tw-${s.id}-${ti}`}>
                {tbl.caption ? <div className="table-caption">{tbl.caption}</div> : null}
                <table className="data">
                  <thead>
                    <tr>
                      {tbl.headers.map((h) => (
                        <th key={h}>{h}</th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {tbl.rows.map((row, i) => (
                      <tr key={i}>
                        {row.map((cell, j) => (
                          <td key={j}>{cell}</td>
                        ))}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            ))}
            <TaskGroup
              kind="read"
              label="Read"
              hint="Tick after you have absorbed the note."
              tasks={s.tasks}
              progress={progress}
              onToggle={onToggle}
            />
            <TaskGroup
              kind="confirm"
              label="Confirm"
              hint="Tick after you verified this is true in the repo or in play."
              tasks={s.tasks}
              progress={progress}
              onToggle={onToggle}
            />
            <TaskGroup
              kind="todo"
              label="Do this"
              hint="Tick after the work is done (code, files, or a command)."
              tasks={s.tasks}
              progress={progress}
              onToggle={onToggle}
            />
          </article>
        ))}

        <label className="gate">
          <input id={`chk-${gate}`} type="checkbox" checked={!!progress[gate]} onChange={() => onToggle(gate)} />
          <div>
            <strong>PHASE GATE — {phase.num} complete</strong>
            <div className="hint">
              Check this only when every exit criterion above is true. Sidebar shows a ✓. {done}/{all} tasks ticked.
            </div>
          </div>
        </label>
      </div>
      <div className="phase-rule phase-rule-end" aria-hidden="true">
        <span className="phase-rule-mark">◇ {phase.num} END</span>
        <span className="phase-rule-line" />
        <span className="phase-rule-mark">◇</span>
      </div>
    </section>
  );
}

function TaskGroup({
  kind,
  label,
  hint,
  tasks,
  progress,
  onToggle,
}: {
  kind: TaskKind;
  label: string;
  hint: string;
  tasks: Task[];
  progress: ProgressMap;
  onToggle: (id: string) => void;
}) {
  const rows = tasks.filter((t) => t.kind === kind);
  if (rows.length === 0) return null;
  return (
    <div className={`task-group task-group-${kind}`}>
      <div className="task-group-head">
        <span className={`task-kind ${kind}`}>{label}</span>
        <span className="task-group-hint">{hint}</span>
      </div>
      <ul className="tasks">
        {rows.map((t) => (
          <li key={t.id} className={`task${progress[t.id] ? " done" : ""}`}>
            <input
              id={`chk-${t.id}`}
              type="checkbox"
              checked={!!progress[t.id]}
              onChange={() => onToggle(t.id)}
            />
            <span className="task-text">
              <span className="task-title">{t.text}</span>
              {t.detail ? <span className="task-detail">{t.detail}</span> : null}
            </span>
            <span className={`task-tag ${t.importance}`}>{t.importance}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}
