export type Role = 'Fan' | 'Admin';
export interface User { id: string; name: string; email: string; role: Role }
export interface AuthResponse { token: string; user: User; refreshToken: string; expiresAt: string }
export interface Match { id: string; name: string; status: 'Scheduled' | 'Live' | 'Completed'; currentInnings: number; teamAId: number; teamBId: number; oversPerInnings: number; startTime: string; autoSimulate: boolean }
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
export interface Scoreboard { match: Match; innings: InningsDto[] }
export interface InningsDto { inningsNumber:number; battingTeam:string; runs:number; wickets:number; overs:string; legalBalls:number; runRate:number; target:number|null; extras:{total:number; wides:number; noBalls:number; byes:number; legByes:number}; currentOver:Ball[]; batting:{playerId:number;name:string;runs:number;balls:number;fours:number;sixes:number;isOut:boolean;dismissal:string|null}[]; bowling:{playerId:number;name:string;overs:string;maidens:number;runs:number;wickets:number;wides:number;noBalls:number;economy:number}[] }
export interface Snapshot { matchId:string; lastSeq:number; savedAt:string; scoreboard:Scoreboard }
export interface InningsSummary { innings:number; highlights:string[]; aiGenerated:boolean }
export interface CreateTeam { name:string; shortName:string; country:string; players:string[] }
export interface CreateMatch { name:string; teamAId:number; teamBId:number; oversPerInnings:number; startTime:string; autoSimulate:boolean }
export interface UpdateMatch { name:string; status:Match['status']; startTime:string }
export interface BallInput { runs:number; extras:number; extraType:Ball['extraType']; wicket:boolean; wicketType:string|null; dismissedPlayerId:number|null; batsmanId:number; bowlerId:number; commentary:string|null }
export interface AdminOverview { teams:number; players:number; fans:number; admins:number; scheduled:number; live:number; completed:number; balls:number; predictions:number; chatMessages:number; pendingCommentary:number; completedCommentary:number; pushSubscriptions:number }
export interface AiStatus { provider:string; fallbackProvider:string; backgroundEnabled:boolean; groqConfigured:boolean; geminiConfigured:boolean; groq:Record<string,unknown>; gemini:Record<string,unknown> }
export interface PushSubscriptionDto { id:string; matchId:string; createdAt:string }
export type Bucket = '0-5' | '6-10' | '11+';
export interface Prediction { id: number; matchId: string; innings: number; over: number; bucket: Bucket; points: number; isScored: boolean }
export interface LeaderboardEntry { rank: number; name: string; totalPoints: number; correctPredictions: number; totalPredictions: number }
export interface ChatMessage { id: number; matchId: string; userName: string; text: string; createdAt: string }
