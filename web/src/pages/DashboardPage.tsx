import { useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api'
import { useResource } from '../useResource'
import { Async } from '../Async'
import styles from '../app.module.css'

export default function DashboardPage() {
  const [department, setDepartment] = useState('')
  const [search, setSearch] = useState('')

  const departments = useResource(() => api.departments(), [])
  const employees = useResource(() => api.employees(department, search), [department, search])

  return (
    <div>
      <h1>Employees</h1>
      <div className={styles.filters}>
        <select value={department} onChange={(e) => setDepartment(e.target.value)}>
          <option value="">All departments</option>
          {departments.data?.map((d) => (
            <option key={d} value={d}>
              {d}
            </option>
          ))}
        </select>
        <input
          placeholder="Find any employee by name or id"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
      </div>

      <Async resource={employees}>
        {(rows) => (
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Department</th>
                <th>Employee id</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((e) => (
                <tr key={e.id}>
                  <td>
                    <Link to={`/employees/${e.id}`}>
                      {e.firstName} {e.lastName}
                    </Link>
                  </td>
                  <td>{e.department}</td>
                  <td>{e.id}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Async>
    </div>
  )
}
