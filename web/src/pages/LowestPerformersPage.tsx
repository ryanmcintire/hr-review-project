import { Link } from 'react-router-dom'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { api, type PerformerRow } from '../api'
import { useResource } from '../useResource'
import { Async } from '../Async'
import styles from '../app.module.css'

const buckets = ['1-2', '2-3', '3-4', '4-5']

function distribution(rows: PerformerRow[]) {
  const counts = buckets.map((range) => ({ range, count: 0 }))
  for (const r of rows) {
    if (r.score == null) continue
    const index = Math.min(buckets.length - 1, Math.max(0, Math.floor(r.score) - 1))
    counts[index].count++
  }
  return counts
}

export default function LowestPerformersPage() {
  const data = useResource(() => api.lowestPerformers(), [])

  return (
    <div>
      <h1>Lowest performers</h1>
      <Async resource={data}>
        {(d) => (
          <>
            <p className={styles.muted}>Current period {d.periodLabel}, your reporting subtree.</p>

            <div className={styles.card}>
              <h2>Score distribution</h2>
              <ResponsiveContainer width="100%" height={240}>
                <BarChart data={distribution(d.rows)} margin={{ top: 10, right: 20, left: -10, bottom: 0 }}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="range" />
                  <YAxis allowDecimals={false} />
                  <Tooltip />
                  <Bar dataKey="count" fill="#2f6feb" />
                </BarChart>
              </ResponsiveContainer>
            </div>

            <table>
              <thead>
                <tr>
                  <th>#</th>
                  <th>Name</th>
                  <th>Department</th>
                  <th>Score</th>
                </tr>
              </thead>
              <tbody>
                {d.rows.map((r, i) => (
                  <tr key={r.employeeId}>
                    <td>{i + 1}</td>
                    <td>
                      <Link to={`/employees/${r.employeeId}`}>{r.name}</Link>
                    </td>
                    <td>{r.department}</td>
                    <td>{r.score ?? '-'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </>
        )}
      </Async>
    </div>
  )
}
