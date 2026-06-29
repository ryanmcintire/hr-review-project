import { Link, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from './auth'
import styles from './app.module.css'

export default function Layout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()

  const onLogout = async () => {
    await logout()
    navigate('/login')
  }

  return (
    <>
      <nav className={styles.nav}>
        <Link to="/" className={styles.brand}>
          Performance Review
        </Link>
        <Link to="/">Dashboard</Link>
        <Link to="/lowest-performers">Lowest performers</Link>
        <span className={styles.spacer} />
        <span className={styles.muted}>
          {user?.name} ({user?.role})
        </span>
        <button onClick={onLogout}>Log out</button>
      </nav>
      <main className={styles.page}>
        <Outlet />
      </main>
    </>
  )
}
