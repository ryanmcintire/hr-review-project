import { useCallback, useEffect, useState } from 'react'

interface Resource<T> {
  data?: T
  loading: boolean
  error?: string
  reload: () => void
}

export function useResource<T>(fetcher: () => Promise<T>, deps: unknown[]): Resource<T> {
  const [state, setState] = useState<{ data?: T; loading: boolean; error?: string }>({ loading: true })

  const reload = useCallback(() => {
    setState((s) => ({ ...s, loading: true, error: undefined }))
    fetcher()
      .then((data) => setState({ loading: false, data }))
      .catch((e) => setState({ loading: false, error: e.message }))
  }, deps)

  useEffect(reload, [reload])

  return { ...state, reload }
}
