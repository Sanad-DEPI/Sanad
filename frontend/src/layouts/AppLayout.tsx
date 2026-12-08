import { NavLink, Outlet } from 'react-router-dom'
import { Button } from '../components/Button'
import { AppRoles } from '../types/roles'
import { useAuth } from '../features/auth/authContext'
import { useNavigate } from 'react-router-dom'

export function AppLayout() {
  const { user, logout, hasRole } = useAuth()
  const navigate = useNavigate()

  return (
    <div className="app-shell" dir="rtl" lang="ar">
      <header className="app-header">
        <div className="brand">
          <span className="brand-mark">S</span>
          <span>SANAD</span>
        </div>

        {user?.isOnboardingComplete && (
          <nav className="app-nav" aria-label="التنقل الرئيسي">
            {hasRole(AppRoles.Beneficiary) && (
              <>
                <NavLink to="/beneficiary/cases">طلباتي</NavLink>
                <NavLink to="/beneficiary/family">أسرتي</NavLink>
              </>
            )}
            {hasRole(AppRoles.Manager) && <NavLink to="/manager">إدارة الأسر</NavLink>}
            {hasRole(AppRoles.Donor) && (
              <>
                <NavLink to="/donate">تبرع</NavLink>
                <NavLink to="/donor/donations">تبرعاتي</NavLink>
              </>
            )}
            {(hasRole(AppRoles.Manager) || hasRole(AppRoles.Treasurer)) && (
              <NavLink to="/donations">التبرعات</NavLink>
            )}
            <NavLink to="/notifications">الإشعارات</NavLink>
            {hasRole(AppRoles.DocumentReviewer) && (
              <>
                <NavLink to="/reviewer/cases">مراجعة الحالات</NavLink>
                <NavLink to="/reviewer/families">الأسر</NavLink>
              </>
            )}
            {hasRole(AppRoles.FieldOfficer) && <NavLink to="/field-officer/cases">التقييم الميداني</NavLink>}
            {(hasRole(AppRoles.Manager) || hasRole(AppRoles.PayoutAuditor) || hasRole(AppRoles.Treasurer)) && (
              <NavLink to="/payouts">عمليات الصرف</NavLink>
            )}
            {(hasRole(AppRoles.Manager) || hasRole(AppRoles.Auditor)) && (
              <>
                <NavLink to="/scoring-rules">قواعد التقييم</NavLink>
                <NavLink to="/audit-logs">سجل التدقيق</NavLink>
              </>
            )}
            {hasRole(AppRoles.SuperAdmin) && <NavLink to="/admin/staff">إدارة الموظفين</NavLink>}
          </nav>
        )}

        <div className="header-actions">
          <span className="header-email" dir="ltr">{user?.email}</span>
          <Button
            variant="ghost"
            size="sm"
            onClick={() => {
              logout()
              navigate('/login', { replace: true })
            }}
          >
            تسجيل الخروج
          </Button>
        </div>
      </header>

      <main className="app-main">
        <Outlet />
      </main>
    </div>
  )
}
