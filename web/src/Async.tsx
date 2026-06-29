import type { ReactNode } from 'react'
import styles from './app.module.css'

interface ResourceLike<T> {
  data?: T
  loading: boolean
  error?: string
}

export function Async<T>({ resource, children }: { resource: ResourceLike<T>; children: (data: T) => ReactNode }) {
  if (resource.loading) return <p className={styles.muted}>Loading...</p>
  if (resource.error) return <p className={styles.error}>{resource.error}</p>
  if (resource.data === undefined) return null
  return <>{children(resource.data)}</>
}
