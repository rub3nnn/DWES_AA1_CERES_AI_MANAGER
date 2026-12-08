// Una función por endpoint del backend. Es el único sitio que conoce las rutas.
import { buildQuery, request, requestRaw } from './client'
import type {
  AiModel, AiModelQuery, AiModelRequest, ApiKey, ApiKeyRequest, ApiKeyUpdateRequest,
  CreatedApiKey, DailyUsage, DateRange, MessagesRequest, MessagesResponse, Plan, PlanQuery,
  PlanRequest, TodayUsage, TopUser, UsageByModel, UsageQuery, UsageRecord, User, UserQuery,
  UserRequest,
} from './types'

export const plansApi = {
  list: (q?: PlanQuery) => request<Plan[]>('GET', `/api/plans${buildQuery(q)}`),
  get: (id: number) => request<Plan>('GET', `/api/plans/${id}`),
  users: (id: number, q?: UserQuery) => request<User[]>('GET', `/api/plans/${id}/users${buildQuery(q)}`),
  create: (body: PlanRequest) => request<Plan>('POST', '/api/plans', body),
  update: (id: number, body: PlanRequest) => request<void>('PUT', `/api/plans/${id}`, body),
  remove: (id: number) => request<void>('DELETE', `/api/plans/${id}`),
}

export const usersApi = {
  list: (q?: UserQuery) => request<User[]>('GET', `/api/users${buildQuery(q)}`),
  get: (id: number) => request<User>('GET', `/api/users/${id}`),
  create: (body: UserRequest) => request<User>('POST', '/api/users', body),
  update: (id: number, body: UserRequest) => request<void>('PUT', `/api/users/${id}`, body),
  remove: (id: number) => request<void>('DELETE', `/api/users/${id}`),
  keys: (id: number, isActive?: boolean) =>
    request<ApiKey[]>('GET', `/api/users/${id}/keys${buildQuery({ isActive })}`),
  createKey: (id: number, body: ApiKeyRequest) => request<CreatedApiKey>('POST', `/api/users/${id}/keys`, body),
  usage: (id: number, q?: UsageQuery) => request<UsageRecord[]>('GET', `/api/users/${id}/usage${buildQuery(q)}`),
  today: (id: number) => request<TodayUsage>('GET', `/api/users/${id}/usage/today`),
}

export const keysApi = {
  get: (id: number) => request<ApiKey>('GET', `/api/keys/${id}`),
  update: (id: number, body: ApiKeyUpdateRequest) => request<void>('PUT', `/api/keys/${id}`, body),
  remove: (id: number) => request<void>('DELETE', `/api/keys/${id}`),
}

export const modelsApi = {
  list: (q?: AiModelQuery) => request<AiModel[]>('GET', `/api/models${buildQuery(q)}`),
  get: (id: number) => request<AiModel>('GET', `/api/models/${id}`),
  usage: (id: number, q?: UsageQuery) => request<UsageRecord[]>('GET', `/api/models/${id}/usage${buildQuery(q)}`),
  create: (body: AiModelRequest) => request<AiModel>('POST', '/api/models', body),
  update: (id: number, body: AiModelRequest) => request<void>('PUT', `/api/models/${id}`, body),
  remove: (id: number) => request<void>('DELETE', `/api/models/${id}`),
}

export const statsApi = {
  usageByModel: (r?: DateRange) => request<UsageByModel[]>('GET', `/api/stats/usage-by-model${buildQuery(r)}`),
  topUsers: (limit: number, r?: DateRange) =>
    request<TopUser[]>('GET', `/api/stats/top-users${buildQuery({ limit, ...r })}`),
  dailyUsage: (days: number) => request<DailyUsage[]>('GET', `/api/stats/daily-usage${buildQuery({ days })}`),
}

export const gatewayApi = {
  /** Usa la clave sk-ceres-… del usuario, igual que haría un cliente externo. */
  async send(apiKey: string, body: MessagesRequest) {
    const { data, headers } = await requestRaw<MessagesResponse>('POST', '/v1/messages', body, { 'x-api-key': apiKey })
    return { data, remainingHeader: headers.get('x-remaining-tokens-today') }
  },
}
