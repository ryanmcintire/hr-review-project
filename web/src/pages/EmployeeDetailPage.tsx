import { Link, useParams } from 'react-router-dom'
import { CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { api } from '../api'
import { useResource } from '../useResource'
import { Async } from '../Async'
import styles from '../app.module.css'

export default function EmployeeDetailPage() {
  const { id } = useParams()
  const employeeId = Number(id)
  const detail = useResource(() => api.employee(employeeId), [employeeId])

  return (
    <Async resource={detail}>
      {(d) => {
        const trend = d.reviews
          .filter((r) => r.overallScore !== null)
          .map((r) => ({ period: r.periodLabel, score: r.overallScore }))

        return (
          <div>
            <h1>
              {d.employee.firstName} {d.employee.middleName} {d.employee.lastName}
            </h1>
            <p className={styles.muted}>
              Employee {d.employee.id} &middot; {d.employee.department} &middot; joined {d.employee.joinDate}
              {d.employee.separationDate && ` · separated ${d.employee.separationDate}`}
            </p>

            <div className={styles.card}>
              <Link to={`/employees/${d.employee.id}/reviews/${d.currentPeriod}`}>
                <button className="primary">Open current-period review</button>
              </Link>
            </div>

            <div className={styles.card}>
              <h2>Score trend</h2>
              {trend.length === 0 ? (
                <p className={styles.muted}>No scored reviews yet.</p>
              ) : (
                <ResponsiveContainer width="100%" height={240}>
                  <LineChart data={trend} margin={{ top: 10, right: 20, left: -10, bottom: 0 }}>
                    <CartesianGrid strokeDasharray="3 3" />
                    <XAxis dataKey="period" />
                    <YAxis domain={[0, 5]} />
                    <Tooltip />
                    <Line type="monotone" dataKey="score" stroke="#2f6feb" strokeWidth={2} />
                  </LineChart>
                </ResponsiveContainer>
              )}
            </div>

            <h2>Reviews</h2>
            <table>
              <thead>
                <tr>
                  <th>Period</th>
                  <th>State</th>
                  <th>Status</th>
                  <th>Score</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {d.reviews.map((r) => (
                  <tr key={r.period}>
                    <td>{r.periodLabel}</td>
                    <td>{r.state}</td>
                    <td>{r.status}</td>
                    <td>{r.overallScore ?? '-'}</td>
                    <td>
                      <Link to={`/employees/${d.employee.id}/reviews/${r.period}`}>open</Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )
      }}
    </Async>
  )
}
