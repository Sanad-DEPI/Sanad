import { Route, Routes } from 'react-router-dom'
import { CompletedOnboardingRoute } from '../features/auth/CompletedOnboardingRoute'
import { LoginPage } from '../features/auth/LoginPage'
import { ProtectedRoute } from '../features/auth/ProtectedRoute'
import { RegisterPage } from '../features/auth/RegisterPage'
import { DashboardPage } from '../features/donations/DashboardPage'
import { DonateEntry } from '../features/donations/DonateEntry'
import { DonorReceiptPage } from '../features/donations/DonorReceiptPage'
import { GuestDonatePage } from '../features/donations/GuestDonatePage'
import { GuestReceiptPage } from '../features/donations/GuestReceiptPage'
import { MyDonationsPage } from '../features/donations/MyDonationsPage'
import { FakePaymentPage } from '../features/donations/FakePaymentPage'
import { PaymentReturnPage } from '../features/donations/PaymentReturnPage'
import { HomePage } from '../features/home/HomePage'
import { StatusPage } from '../features/status/StatusPage'
import { RoleRoute } from '../features/auth/RoleRoute'
import { CaseCreatePage } from '../features/beneficiary/CaseCreatePage'
import { CaseDetailPage } from '../features/beneficiary/CaseDetailPage'
import { CasesPage } from '../features/beneficiary/CasesPage'
import { FamilyOnboardingPage } from '../features/beneficiary/FamilyOnboardingPage'
import { FamilyPage } from '../features/beneficiary/FamilyPage'
import { CaseQueuePage } from '../features/staff/CaseQueuePage'
import { FamilyListPage } from '../features/staff/FamilyListPage'
import { FamilyViewPage } from '../features/staff/FamilyViewPage'
import { FieldCasePage } from '../features/staff/FieldCasePage'
import { FieldNeedsPage } from '../features/staff/FieldNeedsPage'
import { ReviewerCasePage } from '../features/staff/ReviewerCasePage'
import { ManagerCasePage } from '../features/manager/ManagerCasePage'
import { ManagerFamilyPage } from '../features/manager/ManagerFamilyPage'
import { ManagerOverviewPage } from '../features/manager/ManagerOverviewPage'
import { AllocationsPage } from '../features/allocations/AllocationsPage'
import { ManagerNeedsPage } from '../features/allocations/ManagerNeedsPage'
import { RuleSetDetailPage } from '../features/rules/RuleSetDetailPage'
import { RuleSetFormPage } from '../features/rules/RuleSetFormPage'
import { RuleSetsPage } from '../features/rules/RuleSetsPage'
import { PayoutCreatePage } from '../features/payouts/PayoutCreatePage'
import { PayoutDetailPage } from '../features/payouts/PayoutDetailPage'
import { PayoutsPage } from '../features/payouts/PayoutsPage'
import { AdminDonationsPage } from '../features/donations/AdminDonationsPage'
import { TreasurerPurchasesPage } from '../features/purchases/TreasurerPurchasesPage'
import { NotificationsPage } from '../features/notifications/NotificationsPage'
import { AuditLogsPage } from '../features/audit/AuditLogsPage'
import { StaffAdminPage } from '../features/staffAdmin/StaffAdminPage'
import { AppRoles } from '../types/roles'
import { AppLayout } from '../layouts/AppLayout'

// Foundation routes only. Each later build part adds its pages under the matching guard:
//   - public pages sit directly under <Routes>
//   - signed-in pages sit under <ProtectedRoute>, then <RoleRoute roles={[...]}>
//   - beneficiary family/case pages also sit under <CompletedOnboardingRoute>
export default function App() {
  return (
    <Routes>
      <Route index element={<HomePage />} />
      <Route path="login" element={<LoginPage />} />
      <Route path="register" element={<RegisterPage />} />
      <Route path="donate" element={<DonateEntry />} />
      <Route path="donate/guest" element={<GuestDonatePage />} />
      <Route path="payments/fake/:gatewayRef" element={<FakePaymentPage />} />
      <Route path="payments/return" element={<PaymentReturnPage />} />
      <Route path="receipts/guest/:donationId" element={<GuestReceiptPage />} />

      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route path="access-denied" element={<StatusPage kind="accessDenied" />} />
          <Route element={<RoleRoute roles={[AppRoles.Donor]} />}>
            <Route path="dashboard" element={<DashboardPage />} />
            <Route path="donor/donations" element={<MyDonationsPage />} />
            <Route path="donor/donations/:donationId/receipt" element={<DonorReceiptPage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.Beneficiary]} />}>
            <Route path="onboarding/family" element={<FamilyOnboardingPage />} />
            <Route element={<CompletedOnboardingRoute />}>
              <Route path="beneficiary/family" element={<FamilyPage />} />
              <Route path="beneficiary/cases" element={<CasesPage />} />
              <Route path="beneficiary/cases/new" element={<CaseCreatePage />} />
              <Route path="beneficiary/cases/:caseId" element={<CaseDetailPage />} />
            </Route>
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.DocumentReviewer]} />}>
            <Route path="reviewer/cases" element={<CaseQueuePage basePath="/reviewer/cases" variant="reviewer" />} />
            <Route path="reviewer/cases/:caseId" element={<ReviewerCasePage />} />
            <Route path="reviewer/families" element={<FamilyListPage />} />
            <Route path="reviewer/families/:familyId" element={<FamilyViewPage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.FieldOfficer]} />}>
            <Route path="field-officer/cases" element={<CaseQueuePage basePath="/field-officer/cases" variant="field" />} />
            <Route path="field-officer/cases/:caseId" element={<FieldCasePage />} />
            <Route path="field-officer/cases/:caseId/needs" element={<FieldNeedsPage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.Manager]} />}>
            <Route path="manager" element={<ManagerOverviewPage />} />
            <Route path="manager/families" element={<FamilyListPage basePath="/manager/families" />} />
            <Route path="manager/families/:familyId" element={<ManagerFamilyPage />} />
            <Route path="manager/cases" element={<CaseQueuePage basePath="/manager/cases" variant="manager" />} />
            <Route path="manager/cases/:caseId" element={<ManagerCasePage />} />
            <Route path="manager/allocations" element={<AllocationsPage />} />
            <Route path="manager/needs" element={<ManagerNeedsPage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.Manager, AppRoles.Auditor]} />}>
            <Route path="scoring-rules" element={<RuleSetsPage />} />
            <Route path="scoring-rules/:ruleSetId" element={<RuleSetDetailPage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.Manager]} />}>
            <Route path="scoring-rules/new" element={<RuleSetFormPage />} />
            <Route path="scoring-rules/:ruleSetId/edit" element={<RuleSetFormPage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.Manager, AppRoles.PayoutAuditor, AppRoles.Treasurer]} />}>
            <Route path="payouts" element={<PayoutsPage />} />
            <Route path="payouts/:payoutId" element={<PayoutDetailPage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.Manager]} />}>
            <Route path="payouts/new" element={<PayoutCreatePage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.Manager, AppRoles.Treasurer]} />}>
            <Route path="donations" element={<AdminDonationsPage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.Treasurer]} />}>
            <Route path="treasurer/purchases" element={<TreasurerPurchasesPage />} />
          </Route>
          <Route path="notifications" element={<NotificationsPage />} />
          <Route element={<RoleRoute roles={[AppRoles.Manager, AppRoles.Auditor]} />}>
            <Route path="audit-logs" element={<AuditLogsPage />} />
          </Route>
          <Route element={<RoleRoute roles={[AppRoles.SuperAdmin]} />}>
            <Route path="admin/staff" element={<StaffAdminPage />} />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<StatusPage kind="notFound" />} />
    </Routes>
  )
}
