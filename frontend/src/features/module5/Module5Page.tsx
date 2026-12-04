import { Alert } from '../../components/Alert'
import { useAuth } from '../auth/authContext'
import { APPROVED_ACCESS, type Module5Access, type Module5Section } from './access'
import { AuditLogSection } from './AuditLogSection'
import { NotificationsSection } from './NotificationsSection'
import { ReportsSection } from './ReportsSection'
import type { Module5Gateway } from './types'

interface Module5PageProps {
  /** Must be a stable object (module constant or memoised), or the lists reload on every render. */
  gateway: Module5Gateway
  access?: Module5Access
}

export function Module5Page({ gateway, access = APPROVED_ACCESS }: Module5PageProps) {
  const { isAuthenticated, hasRole } = useAuth()
  const can = (section: Module5Section) => isAuthenticated && access[section].some((role) => hasRole(role))
  const hasAny = can('notifications') || can('reports') || can('auditLogs')

  return (
    <section className="page" dir="rtl" lang="ar">
      <div className="page-heading">
        <h1>الإشعارات والتقارير وسجل التدقيق</h1>
      </div>
      {!hasAny && <Alert variant="error">ليست لديك صلاحية للوصول إلى هذه الصفحة.</Alert>}
      {can('notifications') && <NotificationsSection load={gateway.listNotifications} />}
      {can('reports') && (
        <ReportsSection load={gateway.listReports} softDelete={can('deleteReport') ? gateway.softDeleteReport : undefined} />
      )}
      {can('auditLogs') && <AuditLogSection load={gateway.listAuditLogs} />}
    </section>
  )
}
