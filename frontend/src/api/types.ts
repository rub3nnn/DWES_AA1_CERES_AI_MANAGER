// Tipos que reflejan los DTO y modelos del backend (JSON en camelCase).

export type SortOrder = 'asc' | 'desc'

export interface ListQuery {
  sortBy?: string
  order?: SortOrder
}

export interface Plan {
  id: number
  name: string
  dailyTokenLimit: number
  monthlyPrice: number
  isActive: boolean
  createdAt: string
}

export interface PlanRequest {
  name: string
  dailyTokenLimit: number
  monthlyPrice: number
  isActive: boolean
}

export interface PlanQuery extends ListQuery {
  name?: string
  isActive?: boolean
  minDailyLimit?: number
}

export interface User {
  id: number
  name: string
  email: string
  isActive: boolean
  planId: number
  planName: string
  createdAt: string
}

export interface UserRequest {
  name: string
  email: string
  isActive: boolean
  planId: number
}

export interface UserQuery extends ListQuery {
  search?: string
  planId?: number
  isActive?: boolean
}

export interface AiModel {
  id: number
  identifier: string
  displayName: string
  provider: string
  inputPricePerMillion: number
  outputPricePerMillion: number
  contextWindow: number
  isActive: boolean
  createdAt: string
}

export interface AiModelRequest {
  identifier: string
  displayName: string
  provider: string
  inputPricePerMillion: number
  outputPricePerMillion: number
  contextWindow: number
  isActive: boolean
}

export interface AiModelQuery extends ListQuery {
  provider?: string
  isActive?: boolean
  maxOutputPrice?: number
}

export interface ApiKey {
  id: number
  userId: number
  name: string
  hint: string
  isActive: boolean
  createdAt: string
  expiresAt: string | null
  lastUsedAt: string | null
}

export interface CreatedApiKey extends ApiKey {
  key: string
  warning: string
}

export interface ApiKeyRequest {
  name: string
  expiresAt: string | null
}

export interface ApiKeyUpdateRequest extends ApiKeyRequest {
  isActive: boolean
}

export interface UsageRecord {
  id: number
  apiKeyId: number
  userId: number
  aiModelId: number
  modelIdentifier: string
  inputTokens: number
  outputTokens: number
  totalTokens: number
  cost: number
  durationMs: number
  createdAt: string
}

export interface UsageQuery extends ListQuery {
  aiModelId?: number
  apiKeyId?: number
  from?: string
  to?: string
}

export interface TodayUsage {
  userId: number
  plan: string
  dailyTokenLimit: number
  tokensUsedToday: number
  tokensRemaining: number
  requestsToday: number
  costToday: number
  resetsAtUtc: string
}

export interface UsageByModel {
  model: string
  requests: number
  inputTokens: number
  outputTokens: number
  totalCost: number
  averageCost: number
  averageDurationMs: number
}

export interface TopUser {
  userId: number
  name: string
  plan: string
  requests: number
  totalTokens: number
  totalCost: number
}

export interface DailyUsage {
  day: string
  requests: number
  totalTokens: number
  totalCost: number
}

export interface DateRange {
  from?: string
  to?: string
}

// --- Pasarela /v1/messages (formato Anthropic, snake_case) ---

export interface ChatMessage {
  role: 'user' | 'assistant'
  content: string
}

export interface MessagesRequest {
  model: string
  max_tokens: number
  system?: string
  messages: ChatMessage[]
}

export interface MessagesResponse {
  id: string
  type: string
  role: string
  model: string
  content: { type: string; text: string }[]
  stop_reason: string | null
  usage: { input_tokens: number; output_tokens: number }
  gateway: {
    usage_record_id: number
    cost: number
    remaining_tokens_today: number
    applied_max_tokens: number
  }
}
