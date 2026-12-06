import { Navigate, Route, Routes } from 'react-router-dom'
import { AccessDeniedPage } from '../features/access/AccessDeniedPage'
import { LoginPage } from '../features/auth/LoginPage'
import { ProtectedRoute } from '../features/auth/ProtectedRoute'
import { RoleRoute } from '../features/auth/RoleRoute'
import { DashboardPage } from '../features/dashboard/DashboardPage'
import { HomePage } from '../features/home/HomePage'
import { ManagerPage } from '../features/manager/ManagerPage'
import { AppRoles } from '../types/roles'
import { AppLayout } from '../layouts/AppLayout'
import { RootRoute } from './RootRoute'

export default function App() {
  return (
    <Routes>
      <Route index element={<RootRoute home={<HomePage />} />} />
      <Route path="login" element={<LoginPage />} />

      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route path="access-denied" element={<AccessDeniedPage />} />
          <Route
            path="dashboard"
            element={
              <RoleRoute roles={[AppRoles.Donor]}>
                <DashboardPage />
              </RoleRoute>
            }
          />
          <Route
            path="manager"
            element={
              <RoleRoute roles={[AppRoles.Manager]}>
                <ManagerPage />
              </RoleRoute>
            }
          />
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/login" replace />} />
    </Routes>
  )
}
