import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as rules from '../../services/rulesService'
import type { AppRole } from '../../types/roles'
import type { RuleSet } from '../../types/rules'
import { AuthContext, type AuthContextValue } from '../auth/authContext'
import { RuleSetDetailPage } from './RuleSetDetailPage'
import { RuleSetFormPage } from './RuleSetFormPage'
import { RuleSetsPage } from './RuleSetsPage'

const draft: RuleSet = {
  id: 'r1', name: null, version: 2, status: 'Draft', reviewOutcome: null, reviewComment: null,
  financialWeight: 40, socialWeight: 30, healthWeight: 20, educationWeight: 10,
  povertyThreshold: 3500, waitLambda: 0.05, waitMaxDays: 180, pointTablesJson: '{"a":1}', extras: [],
}

function auth(role: AppRole): AuthContextValue {
  return {
    status: 'authenticated', user: { email: 'a@b.c', roles: [role], expiresAtUtc: '' }, isAuthenticated: true,
    onboardingComplete: null, login: async () => { throw new Error('unused') }, logout: async () => {},
    refreshAfterOnboarding: async () => {}, hasRole: (r) => r === role,
  }
}

function renderAt(path: string, role: AppRole) {
  return render(
    <AuthContext.Provider value={auth(role)}>
      <MemoryRouter initialEntries={[path]}>
        <LanguageProvider>
          <Routes>
            <Route path="scoring-rules" element={<RuleSetsPage />} />
            <Route path="scoring-rules/new" element={<RuleSetFormPage />} />
            <Route path="scoring-rules/:ruleSetId" element={<RuleSetDetailPage />} />
            <Route path="scoring-rules/:ruleSetId/edit" element={<RuleSetFormPage />} />
          </Routes>
        </LanguageProvider>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}

describe('scoring rule pages', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('lists rule sets with the active one on top; only the Manager can start a draft', async () => {
    vi.spyOn(rules, 'listRuleSets').mockResolvedValue([draft, { ...draft, id: 'r0', version: 1, status: 'Active' }])
    vi.spyOn(rules, 'getActiveRuleSet').mockResolvedValue({ ruleSet: { ...draft, id: 'r0', version: 1, status: 'Active' } })
    renderAt('/scoring-rules', 'Manager')
    expect(await screen.findByRole('link', { name: 'New draft' })).toHaveAttribute('href', '/scoring-rules/new')
    expect((await screen.findAllByRole('link', { name: 'Version 1' })).length).toBeGreaterThan(0)
    expect(await screen.findByRole('link', { name: 'Version 2' })).toHaveAttribute('href', '/scoring-rules/r1')
  })

  it('shows the Auditor no New draft link', async () => {
    vi.spyOn(rules, 'listRuleSets').mockResolvedValue([draft])
    vi.spyOn(rules, 'getActiveRuleSet').mockResolvedValue({ ruleSet: null })
    renderAt('/scoring-rules', 'Auditor')
    expect(await screen.findByText('No rule set is active yet.')).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'New draft' })).not.toBeInTheDocument()
  })

  it('gives the Auditor review actions only, never edit, approve or activate', async () => {
    vi.spyOn(rules, 'findRuleSet').mockResolvedValue({ ruleSet: draft })
    renderAt('/scoring-rules/r1', 'Auditor')
    expect(await screen.findByRole('button', { name: 'Review: approve' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Review: reject' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Approve rule set' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Activate rule set' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Edit draft' })).not.toBeInTheDocument()
  })

  it('needs a comment to reject in review, then sends the outcome once', async () => {
    vi.spyOn(rules, 'findRuleSet').mockResolvedValue({ ruleSet: draft })
    const review = vi.spyOn(rules, 'reviewRuleSet').mockResolvedValue(draft)
    renderAt('/scoring-rules/r1', 'Auditor')
    await userEvent.click(await screen.findByRole('button', { name: 'Review: reject' }))
    await userEvent.click(screen.getByRole('button', { name: 'Review: reject' }))
    expect(review).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Reason for rejecting'), 'Weights favour finance too much')
    await userEvent.click(screen.getByRole('button', { name: 'Review: reject' }))
    expect(review).toHaveBeenCalledTimes(1)
    expect(review).toHaveBeenCalledWith('r1', 'Rejected', 'Weights favour finance too much')
    expect(await screen.findByText('Your review is recorded.')).toBeInTheDocument()
  })

  it('lets the Auditor approve in review without a comment', async () => {
    vi.spyOn(rules, 'findRuleSet').mockResolvedValue({ ruleSet: draft })
    const review = vi.spyOn(rules, 'reviewRuleSet').mockResolvedValue(draft)
    renderAt('/scoring-rules/r1', 'Auditor')
    await userEvent.click(await screen.findByRole('button', { name: 'Review: approve' }))
    await userEvent.click(screen.getByRole('button', { name: 'Review: approve' }))
    expect(review).toHaveBeenCalledWith('r1', 'Approved', '')
  })

  it('gives the Manager edit and approve on a draft, with a warning when no review is on record', async () => {
    vi.spyOn(rules, 'findRuleSet').mockResolvedValue({ ruleSet: draft })
    renderAt('/scoring-rules/r1', 'Manager')
    expect(await screen.findByRole('link', { name: 'Edit draft' })).toHaveAttribute('href', '/scoring-rules/r1/edit')
    expect(screen.getByRole('button', { name: 'Approve rule set' })).toBeInTheDocument()
    expect(screen.getByText(/No Auditor approval is recorded/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Review: approve' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Activate rule set' })).not.toBeInTheDocument()
  })

  it('activates an approved set only after confirmation', async () => {
    vi.spyOn(rules, 'findRuleSet').mockResolvedValue({ ruleSet: { ...draft, status: 'Approved', reviewOutcome: 'Approved' } })
    const activate = vi.spyOn(rules, 'activateRuleSet').mockResolvedValue(draft)
    renderAt('/scoring-rules/r1', 'Manager')
    await userEvent.click(await screen.findByRole('button', { name: 'Activate rule set' }))
    expect(activate).not.toHaveBeenCalled()
    expect(screen.getByText('Activate this rule set?')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Activate rule set' }))
    expect(activate).toHaveBeenCalledTimes(1)
    expect(await screen.findByText('Rule set activated.')).toBeInTheDocument()
  })

  it('shows the server message when approval is refused', async () => {
    vi.spyOn(rules, 'findRuleSet').mockResolvedValue({ ruleSet: draft })
    vi.spyOn(rules, 'approveRuleSet').mockRejectedValue(new Error('The Auditor review is required first.'))
    renderAt('/scoring-rules/r1', 'Manager')
    await userEvent.click(await screen.findByRole('button', { name: 'Approve rule set' }))
    await userEvent.click(screen.getByRole('button', { name: 'Approve rule set' }))
    expect(await screen.findByText('The Auditor review is required first.')).toBeInTheDocument()
  })

  it('says so when the rule set does not exist', async () => {
    vi.spyOn(rules, 'findRuleSet').mockResolvedValue({ ruleSet: null })
    renderAt('/scoring-rules/zzz', 'Manager')
    expect(await screen.findByText('This rule set was not found.')).toBeInTheDocument()
  })

  it('blocks a new draft whose weights do not add up and sends nothing', async () => {
    const create = vi.spyOn(rules, 'createRuleSet').mockResolvedValue(draft)
    renderAt('/scoring-rules/new', 'Manager')
    const fill = async (label: string, value: string) => userEvent.type(screen.getByLabelText(label), value)
    await fill('Financial weight', '50')
    await fill('Social weight', '30')
    await fill('Health weight', '20')
    await fill('Education weight', '10')
    await fill('Poverty threshold', '3500')
    await fill('Waiting-time lambda', '0.05')
    await fill('Maximum waiting days', '180')
    await userEvent.click(screen.getByLabelText('Point tables (JSON)'))
    await userEvent.paste('{"a":1}')
    expect(screen.getByText('Total of weights: 110')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Save draft' }))
    expect(create).not.toHaveBeenCalled()
    expect(screen.getByText(/The weights must add up to one of/)).toBeInTheDocument()
  })

  it('saves a valid draft once and opens it', async () => {
    const create = vi.spyOn(rules, 'createRuleSet').mockResolvedValue(draft)
    vi.spyOn(rules, 'findRuleSet').mockResolvedValue({ ruleSet: draft })
    renderAt('/scoring-rules/new', 'Manager')
    const fill = async (label: string, value: string) => userEvent.type(screen.getByLabelText(label), value)
    await fill('Financial weight', '40')
    await fill('Social weight', '30')
    await fill('Health weight', '20')
    await fill('Education weight', '10')
    await fill('Poverty threshold', '3500')
    await fill('Waiting-time lambda', '0.05')
    await fill('Maximum waiting days', '180')
    await userEvent.click(screen.getByLabelText('Point tables (JSON)'))
    await userEvent.paste('{"a":1}')
    await userEvent.click(screen.getByRole('button', { name: 'Save draft' }))
    expect(create).toHaveBeenCalledTimes(1)
    expect(await screen.findByText('Scoring rule set')).toBeInTheDocument()
  })

  it('refuses to edit a rule set that is not a draft', async () => {
    vi.spyOn(rules, 'findRuleSet').mockResolvedValue({ ruleSet: { ...draft, status: 'Active' } })
    renderAt('/scoring-rules/r1/edit', 'Manager')
    expect(await screen.findByText('Only a draft rule set can be edited.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Save draft' })).not.toBeInTheDocument()
  })
})
