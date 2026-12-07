import { Navigate, Route, Routes } from 'react-router-dom'
import { HomePage } from '../features/home/HomePage'
import { AccessDeniedPage } from '../features/access/AccessDeniedPage'
import { DesignPreviewPage } from '../features/design/DesignPreviewPage'
import { ManagerPage } from '../features/manager/ManagerPage'
import { AppLayout } from '../layouts/AppLayout'

export default function App() {
  return (
    <Routes>
      <Route index element={<HomePage />} />
      <Route element={<AppLayout />}>
        <Route path="design" element={<DesignPreviewPage />} />
        <Route path="manager" element={<ManagerPage />} />
        <Route path="access-denied" element={<AccessDeniedPage />} />
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
