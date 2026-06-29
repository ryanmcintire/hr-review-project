import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth'
import styles from '../app.module.css'

const testCreds = [
  { username: 'anthony.langosh@example.com', password: 'admin', role: 'admin' },
  { username: 'reynold.gibson@example.com', password: 'pw', role: 'manager (skip-level)' },
  { username: 'daren.emmerich@example.com', password: 'pw', role: 'manager' },
  { username: 'briana.dietrich@example.com', password: 'pw', role: 'manager' },
]

export default function LoginPage() {
  const { user, login } = useAuth()
  const navigate = useNavigate()
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string>()

  if (user) return <Navigate to="/" replace />

  const onSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setError(undefined)
    try {
      await login(username, password)
      navigate('/')
    } catch {
      setError('Invalid username or password')
    }
  }

  return (
    <div className={styles.loginWrap}>
      <h1>Sign in</h1>
      <form onSubmit={onSubmit}>
        <div className={styles.field}>
          <label>Username</label>
          <input value={username} onChange={(e) => setUsername(e.target.value)} autoFocus />
        </div>
        <div className={styles.field}>
          <label>Password</label>
          <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} />
        </div>
        {error && <p className={styles.error}>{error}</p>}
        <button type="submit" className="primary">
          Sign in
        </button>
      </form>

      {import.meta.env.DEV && (
        <div className={styles.creds}>
          <strong>Test users</strong>
          <table>
            <thead>
              <tr>
                <th>user</th>
                <th>pass</th>
                <th>role</th>
              </tr>
            </thead>
            <tbody>
              {testCreds.map((c) => (
                <tr key={c.username}>
                  <td>{c.username}</td>
                  <td>{c.password}</td>
                  <td>{c.role}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
