import { useTranslation } from '../../i18n/languageContext'
import { ruleTitle } from '../../lib/ruleSet'
import { shortId } from '../../lib/shortId'
import type { RuleSet } from '../../types/rules'

export function useRuleTitle() {
  const { t, formatNumber } = useTranslation()
  return (set: RuleSet) =>
    ruleTitle(set, (version) => t('rules.version', { version: formatNumber(version) }), t('rules.unnamed', { id: shortId(set.id) }))
}
