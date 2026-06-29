export interface CurrentUser {
  username: string
  role: string
  employeeId: number
  name: string
}

export interface EmployeeSummary {
  id: number
  firstName: string
  middleName?: string | null
  lastName: string
  department: string
  joinDate: string
  separationDate?: string | null
}

export interface ReviewSummary {
  period: number
  periodLabel: string
  state: string
  status: string
  overallScore: number | null
}

export interface EmployeeDetail {
  employee: EmployeeSummary
  currentPeriod: number
  reviews: ReviewSummary[]
}

export interface CriterionRating {
  key: string
  label: string
  weight: number
  score: number | null
  justification: string | null
}

export interface ChangeLogEntry {
  timestamp: string
  actorId: number
  event: string
  field?: string | null
  before?: string | null
  after?: string | null
}

export interface Review {
  employeeId: number
  period: number
  periodLabel: string
  managerId: number
  state: string
  status: string
  editable: boolean
  criteria: CriterionRating[]
  overallNote: string | null
  customerServiceRating: number | null
  customerServiceAnnotation: string | null
  unexcusedAbsences: number
  scorePreview: number | null
  overallScore: number | null
  createdAt: string | null
  updatedAt: string | null
  submittedAt: string | null
  changeLog: ChangeLogEntry[]
}

export interface Survey {
  id: number
  rating: number
  voided: boolean
}

export interface PerformerRow {
  employeeId: number
  name: string
  department: string
  score: number | null
}

export interface LowestPerformers {
  period: number
  periodLabel: string
  rows: PerformerRow[]
}

export interface ScoringConfig {
  criteria: { key: string; label: string; weight: number }[]
  customerSatisfactionWeight: number
  absenceWeight: number
}

export class ApiError extends Error {
  status: number
  fields?: Record<string, string> | null
  constructor(status: number, message: string, fields?: Record<string, string> | null) {
    super(message)
    this.status = status
    this.fields = fields
  }
}

async function http<T>(path: string, options?: RequestInit): Promise<T> {
  const res = await fetch(`/api${path}`, {
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    ...options,
  })
  if (!res.ok) {
    let body: { message?: string; fields?: Record<string, string> } | undefined
    try {
      body = await res.json()
    } catch {
      body = undefined
    }
    throw new ApiError(res.status, body?.message ?? res.statusText, body?.fields)
  }
  const text = await res.text()
  return (text ? JSON.parse(text) : undefined) as T
}

export const api = {
  me: () => http<CurrentUser>('/auth/me'),
  login: (username: string, password: string) =>
    http<CurrentUser>('/auth/login', { method: 'POST', body: JSON.stringify({ username, password }) }),
  logout: () => http<void>('/auth/logout', { method: 'POST' }),

  employees: (department?: string, search?: string) => {
    const params = new URLSearchParams()
    if (department) params.set('department', department)
    if (search) params.set('search', search)
    const query = params.toString()
    return http<EmployeeSummary[]>(`/employees${query ? `?${query}` : ''}`)
  },
  departments: () => http<string[]>('/departments'),
  employee: (id: number) => http<EmployeeDetail>(`/employees/${id}`),

  review: (employeeId: number, period: number) => http<Review>(`/reviews/${employeeId}/${period}`),
  surveys: (employeeId: number, period: number) => http<Survey[]>(`/reviews/${employeeId}/${period}/surveys`),
  startReview: (employeeId: number, period: number) =>
    http<Review>(`/reviews/${employeeId}/${period}/start`, { method: 'POST' }),
  saveReview: (employeeId: number, period: number, ratings: Record<string, { score: number; justification: string }>, overallNote: string | null) =>
    http<Review>(`/reviews/${employeeId}/${period}`, { method: 'PUT', body: JSON.stringify({ ratings, overallNote }) }),
  submitReview: (employeeId: number, period: number) =>
    http<Review>(`/reviews/${employeeId}/${period}/submit`, { method: 'POST' }),
  annotate: (employeeId: number, period: number, annotation: string | null) =>
    http<Review>(`/reviews/${employeeId}/${period}/annotation`, { method: 'PUT', body: JSON.stringify({ annotation }) }),
  voidSurvey: (surveyId: number) => http<void>(`/surveys/${surveyId}/void`, { method: 'POST' }),

  lowestPerformers: () => http<LowestPerformers>('/lowest-performers'),
  scoringConfig: () => http<ScoringConfig>('/scoring-config'),
}
