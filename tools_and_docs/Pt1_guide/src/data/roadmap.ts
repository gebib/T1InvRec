import type { Phase } from "../types";
import { allTaskIds as collectIds, phaseGateId, phaseTaskIds } from "./helpers";
import { PHASE_PT02, PHASE_PT03, PHASE_PT04, PHASE_PT05, PHASE_PT06 } from "./phases/client";
import { PHASE_PT00, PHASE_PT01 } from "./phases/freeze";
import {
  PHASE_PT07,
  PHASE_PT08,
  PHASE_PT09,
  PHASE_PT10,
  PHASE_PT11,
  PHASE_PT12,
  PHASE_PT13,
  PHASE_PT14,
} from "./phases/game";
import { PHASE_PT19, PHASE_PT20, PHASE_PT21 } from "./phases/gameplay";
import { PHASE_PT15, PHASE_PT16, PHASE_PT17, PHASE_PT18 } from "./phases/online";

export const PHASES: Phase[] = [
  PHASE_PT00,
  PHASE_PT01,
  PHASE_PT02,
  PHASE_PT03,
  PHASE_PT04,
  PHASE_PT05,
  PHASE_PT06,
  PHASE_PT07,
  PHASE_PT08,
  PHASE_PT09,
  PHASE_PT10,
  PHASE_PT11,
  PHASE_PT12,
  PHASE_PT13,
  PHASE_PT14,
  PHASE_PT15,
  PHASE_PT16,
  PHASE_PT17,
  PHASE_PT18,
  PHASE_PT19,
  PHASE_PT20,
  PHASE_PT21,
];

export function allTaskIds(): string[] {
  return collectIds(PHASES);
}

export { phaseGateId, phaseTaskIds };
