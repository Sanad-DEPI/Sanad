import markLight from '../assets/logo-mark-light.png'
import { useTranslation } from '../i18n/languageContext'

export function IntroCurtain({ onDone }: { onDone: () => void }) {
  const { t } = useTranslation()

  return (
    <div
      className="intro"
      aria-hidden="true"
      onAnimationEnd={(event) => {
        if (event.target === event.currentTarget) {
          onDone()
        }
      }}
    >
      <img className="intro__logo" src={markLight} alt="" />
      <span className="intro__brand">{t('brand.name')}</span>
      <span className="intro__line" />
    </div>
  )
}
