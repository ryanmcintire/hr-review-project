import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api, ApiError, type Review, type ScoringConfig, type Survey } from '../api'
import { useResource } from '../useResource'
import styles from '../app.module.css'

type Ratings = Record<string, { score: number; justification: string }>

function computePreview(config: ScoringConfig, ratings: Ratings, customer: number | null, absences: number): number | null {
  for (const c of config.criteria) {
    if (!ratings[c.key]?.score) return null
  }
  let criteriaTotal = 0
  for (const c of config.criteria) criteriaTotal += c.weight * ratings[c.key].score
  const positive =
    customer != null
      ? config.customerSatisfactionWeight * customer + criteriaTotal
      : criteriaTotal / (1 - config.customerSatisfactionWeight)
  return Math.round((positive - config.absenceWeight * absences) * 100) / 100
}

export default function ReviewEditorPage() {
  const { id, period } = useParams()
  const employeeId = Number(id)
  const periodNum = Number(period)

  const review = useResource(() => api.review(employeeId, periodNum), [employeeId, periodNum])
  const config = useResource(() => api.scoringConfig(), [])
  const surveys = useResource(() => api.surveys(employeeId, periodNum), [employeeId, periodNum])

  if (review.loading || config.loading) return <p className={styles.muted}>Loading...</p>
  if (review.error) return <p className={styles.error}>{review.error}</p>
  if (!review.data || !config.data) return null

  return (
    <Editor
      key={review.data.updatedAt ?? review.data.state}
      review={review.data}
      config={config.data}
      surveys={surveys.data ?? []}
      reload={() => {
        review.reload()
        surveys.reload()
      }}
    />
  )
}

function Editor({
  review,
  config,
  surveys,
  reload,
}: {
  review: Review
  config: ScoringConfig
  surveys: Survey[]
  reload: () => void
}) {
  const initial: Ratings = {}
  for (const c of review.criteria) initial[c.key] = { score: c.score ?? 0, justification: c.justification ?? '' }

  const [ratings, setRatings] = useState<Ratings>(initial)
  const [overallNote, setOverallNote] = useState(review.overallNote ?? '')
  const [annotation, setAnnotation] = useState(review.customerServiceAnnotation ?? '')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  const editable = review.editable
  const preview = computePreview(config, ratings, review.customerServiceRating, review.unexcusedAbsences)

  const run = async (action: () => Promise<unknown>) => {
    setBusy(true)
    setError(undefined)
    try {
      await action()
      reload()
    } catch (e) {
      setError(e instanceof ApiError ? e.message : String(e))
    } finally {
      setBusy(false)
    }
  }

  const payload = () => {
    const out: Record<string, { score: number; justification: string }> = {}
    for (const c of config.criteria) {
      const r = ratings[c.key]
      if (r && r.score >= 1) out[c.key] = { score: r.score, justification: r.justification }
    }
    return out
  }

  const setScore = (key: string, score: number) =>
    setRatings((r) => ({ ...r, [key]: { score, justification: r[key]?.justification ?? '' } }))
  const setJustification = (key: string, justification: string) =>
    setRatings((r) => ({ ...r, [key]: { score: r[key]?.score ?? 0, justification } }))

  return (
    <div>
      <p>
        <Link to={`/employees/${review.employeeId}`}>&larr; back to employee</Link>
      </p>
      <h1>Review {review.periodLabel}</h1>
      <p>
        <span className={styles.badge}>{review.status}</span> <span className={styles.muted}>state: {review.state}</span>
      </p>

      {error && <p className={styles.error}>{error}</p>}

      {review.state === 'NotStarted' && editable && (
        <div className={styles.card}>
          <p>This review has not been started.</p>
          <button className="primary" disabled={busy} onClick={() => run(() => api.startReview(review.employeeId, review.period))}>
            Start review
          </button>
        </div>
      )}

      <div className={styles.card}>
        <h2>External data (read-only)</h2>
        <div className={styles.row}>
          <div>
            <div className={styles.muted}>Customer satisfaction</div>
            <div className={styles.score}>{review.customerServiceRating?.toFixed(2) ?? '-'}</div>
          </div>
          <div>
            <div className={styles.muted}>Unexcused absences</div>
            <div className={styles.score}>{review.unexcusedAbsences}</div>
          </div>
        </div>

        {surveys.length > 0 && (
          <table>
            <thead>
              <tr>
                <th>Survey</th>
                <th>Rating</th>
                <th>Status</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {surveys.map((s) => (
                <tr key={s.id}>
                  <td>#{s.id}</td>
                  <td>{s.rating}</td>
                  <td>{s.voided ? 'voided' : 'counted'}</td>
                  <td>
                    {editable && !s.voided && (
                      <button disabled={busy} onClick={() => run(() => api.voidSurvey(s.id))}>
                        void
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}

        <div className={styles.field} style={{ marginTop: '1rem' }}>
          <label>Survey annotation</label>
          <textarea
            value={annotation}
            disabled={!editable}
            onChange={(e) => setAnnotation(e.target.value)}
          />
          {editable && (
            <button
              disabled={busy}
              onClick={() => run(() => api.annotate(review.employeeId, review.period, annotation || null))}
            >
              Save annotation
            </button>
          )}
        </div>
      </div>

      <div className={styles.card}>
        <h2>Criteria</h2>
        {config.criteria.map((c) => {
          const r = ratings[c.key]
          return (
            <div key={c.key} className={styles.criterion}>
              <strong>{c.label}</strong> <span className={styles.muted}>(weight {c.weight})</span>
              <div className={styles.field}>
                <label>Score</label>
                {editable ? (
                  <select value={r?.score || ''} onChange={(e) => setScore(c.key, Number(e.target.value))}>
                    <option value="">-</option>
                    {[1, 2, 3, 4, 5].map((n) => (
                      <option key={n} value={n}>
                        {n}
                      </option>
                    ))}
                  </select>
                ) : (
                  <div>{r?.score || '-'}</div>
                )}
              </div>
              <div className={styles.field}>
                <label>Justification</label>
                {editable ? (
                  <textarea value={r?.justification ?? ''} onChange={(e) => setJustification(c.key, e.target.value)} />
                ) : (
                  <div className={styles.muted}>{r?.justification || '-'}</div>
                )}
              </div>
            </div>
          )
        })}

        <div className={styles.field} style={{ marginTop: '1rem' }}>
          <label>Overall note</label>
          {editable ? (
            <textarea value={overallNote} onChange={(e) => setOverallNote(e.target.value)} />
          ) : (
            <div className={styles.muted}>{review.overallNote || '-'}</div>
          )}
        </div>
      </div>

      <div className={styles.card}>
        <div className={styles.muted}>{review.state === 'Submitted' ? 'Final score' : 'Live preview'}</div>
        <div className={styles.score}>
          {review.state === 'Submitted' ? (review.overallScore ?? '-') : (preview ?? 'incomplete')}
        </div>
        {editable && (
          <div className={styles.row} style={{ marginTop: '1rem' }}>
            <button
              disabled={busy}
              onClick={() => run(() => api.saveReview(review.employeeId, review.period, payload(), overallNote || null))}
            >
              Save draft
            </button>
            <button
              className="primary"
              disabled={busy}
              onClick={() => run(() => api.submitReview(review.employeeId, review.period))}
            >
              Submit
            </button>
          </div>
        )}
      </div>

      {review.changeLog.length > 0 && (
        <div className={styles.card}>
          <h2>Change log</h2>
          <table>
            <thead>
              <tr>
                <th>When</th>
                <th>Actor</th>
                <th>Event</th>
              </tr>
            </thead>
            <tbody>
              {review.changeLog.map((c, i) => (
                <tr key={i}>
                  <td>{new Date(c.timestamp).toLocaleString()}</td>
                  <td>{c.actorId === 0 ? 'system' : c.actorId}</td>
                  <td>{c.event}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
