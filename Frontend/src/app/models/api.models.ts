export type Role = 'Fan' | 'Admin';
export interface User { id: string; name: string; email: string; role: Role }
export interface AuthResponse { token: string; user: User; refreshToken: string; expiresAt: string }
export interface Match { id: string; name: string; status: 'Scheduled' | 'Live' | 'Completed'; currentInnings: number; teamAId: number; teamBId: number; oversPerInnings: number; startTime: string }
export interface Player { id: number; name: string; role: string }
export interface Team { id: number; name: string; shortName: string; country: string; players: Player[] }
export interface Ball {
  type: 'ball'; seq: number; matchId: string; innings: number; over: number; ball: number;
  runs: number; extras: number; extraType: 'None' | 'Wide' | 'NoBall' | 'Bye' | 'LegBye';
  isLegalDelivery: boolean; wicket: boolean; wicketType: string | null;
  batsmanId: number; bowlerId: number; dismissedPlayerId: number | null; commentary: string | null; createdAt: string;
}
export interface Commentary { type: 'commentary'; matchId: string; ballSeq: number; commentary: string }
export interface BallsResponse { balls: Ball[] }
export interface Scoreboard { match: Match; innings: unknown[] }
export type Bucket = '0-5' | '6-10' | '11+';
export interface Prediction { id: number; matchId: string; innings: number; over: number; bucket: Bucket; points: number; isScored: boolean }
export interface LeaderboardEntry { rank: number; name: string; totalPoints: number; correctPredictions: number; totalPredictions: number }
export interface ChatMessage { id: number; matchId: string; userName: string; text: string; createdAt: string }
