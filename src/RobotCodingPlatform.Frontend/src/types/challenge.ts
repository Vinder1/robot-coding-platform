export interface ChallengeObstacle {
  x: number;
  y: number;
}

export interface ChallengeSummary {
  id: string;
  name: string;
  width: number;
  height: number;
  startX: number;
  startY: number;
  goalX: number;
  goalY: number;
  obstacleCount: number;
  hiddenMapCount: number;
  createdAt: string;
}

export interface Challenge extends Omit<ChallengeSummary, 'obstacleCount'> {
  description: string;
  obstacles: ChallengeObstacle[];
}

export interface ChallengeHiddenMap {
  id: string;
  name: string;
  position: number;
  width: number;
  height: number;
  startX: number;
  startY: number;
  goalX: number;
  goalY: number;
  obstacles: ChallengeObstacle[];
}

/** Полное испытание для админского редактирования, включая скрытые карты. */
export interface ChallengeAdmin extends Omit<Challenge, 'hiddenMapCount'> {
  hiddenMaps: ChallengeHiddenMap[];
}
