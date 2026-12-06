import { useTranslation } from '../i18n/languageContext'
import { Button } from './Button'

export function LanguageSwitch({ tone = 'default' }: { tone?: 'default' | 'dark' }) {
  const { language, toggleLanguage, t } = useTranslation()

  return (
    <Button
      variant={tone === 'dark' ? 'on-dark' : 'ghost'}
      size="sm"
      onClick={toggleLanguage}
      aria-label={t('language.switchTo')}
      lang={language === 'ar' ? 'en' : 'ar'}
    >
      {t('language.switchLabel')}
    </Button>
  )
}
