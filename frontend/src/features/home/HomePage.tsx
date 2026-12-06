import { useState, type CSSProperties, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { useLanguage } from '../../app/i18n/useLanguage'
import { Progress } from '../../components/Progress'
import { Coin3D } from './Coin3D'
import { GiveCard } from './GiveCard'
import { homeContent, type HomeContent, type StatItem } from './homeContent'
import { useCountUp, useInView } from './hooks'
import { Reveal } from './Reveal'
import { Scene } from './Scenes'
import { SiteHeader } from './SiteHeader'
import './home.css'

function StatCard({ stat, index }: { stat: StatItem; index: number }) {
  const { formatNumber } = useLanguage()
  const [ref, visible] = useInView<HTMLElement>(0.4)
  const value = useCountUp(stat.value, visible)

  return (
    <article ref={ref} className="stat-card" style={{ '--stack-index': index } as CSSProperties}>
      <span className="stat-card__number">
        {formatNumber(value)}
        {stat.suffix}
      </span>
      <span className="stat-card__label">{stat.label}</span>
    </article>
  )
}

function Marquee({ items, slow = false }: { items: string[]; slow?: boolean }) {
  const classes = slow ? 'marquee marquee--slow' : 'marquee'
  return (
    <div className={classes}>
      <div className="marquee__track">
        {[0, 1].map((copy) => (
          <ul key={copy} className="marquee__group" aria-hidden={copy === 1}>
            {items.map((item) => (
              <li key={item} className="marquee__item">
                {item}
              </li>
            ))}
          </ul>
        ))}
      </div>
    </div>
  )
}

function Hero({ content }: { content: HomeContent }) {
  const { formatNumber, language } = useLanguage()
  const initials = language === 'ar' ? ['أ', 'م', 'س', 'ن'] : ['A', 'M', 'S', 'N']

  return (
    <section className="masthead" id="top">
      <div className="masthead__art">
        <Scene name="hero" />
      </div>
      <div className="masthead__scrim" />
      <div className="wrap masthead__grid">
        <div className="masthead__copy">
          <p className="eyebrow eyebrow--light">{content.hero.eyebrow}</p>
          <h1 className="masthead__title">{content.hero.title}</h1>
          <p className="masthead__text">{content.hero.text}</p>
          <div className="masthead__actions">
            <a className="button button--on-dark button--lg" href="#approach">
              {content.hero.cta}
            </a>
          </div>
          <a className="masthead__alert" href="#campaigns">
            <span className="masthead__alert-dot" aria-hidden="true" />
            <span>
              <strong>{content.hero.alertLabel}</strong>
              {' · '}
              {content.hero.alertText}
            </span>
          </a>
          <div className="masthead__donors">
            <span className="avatars" aria-hidden="true">
              {initials.map((letter) => (
                <span key={letter} className="avatars__item">
                  {letter}
                </span>
              ))}
            </span>
            <span>
              {formatNumber(3210)} {content.hero.donors}
            </span>
          </div>
        </div>
        <div className="masthead__give">
          <GiveCard />
        </div>
      </div>
    </section>
  )
}

function Impact({ content }: { content: HomeContent }) {
  return (
    <section className="impact" id="impact">
      <div className="wrap">
        <Reveal className="section-head">
          <h2 className="section-head__title">{content.impact.title}</h2>
          <p className="section-head__text">{content.impact.text}</p>
        </Reveal>
        <div className="impact__body">
          <div className="impact__photo">
            <Scene name="harvest" />
          </div>
          <div className="impact__stack">
            {content.impact.stats.map((stat, index) => (
              <StatCard key={stat.label} stat={stat} index={index} />
            ))}
          </div>
        </div>
      </div>
    </section>
  )
}

function Partners({ content }: { content: HomeContent }) {
  return (
    <section className="partners" aria-label={content.partners.title}>
      <p className="partners__title">{content.partners.title}</p>
      <Marquee items={content.partners.names} slow />
    </section>
  )
}

function Work({ content }: { content: HomeContent }) {
  const [active, setActive] = useState(0)
  const item = content.work.items[active]

  return (
    <section className="work" id="approach">
      <div className="wrap">
        <Reveal className="section-head section-head--split">
          <div>
            <h2 className="section-head__title">{content.work.title}</h2>
            <p className="section-head__text">{content.work.text}</p>
          </div>
        </Reveal>
        <div className="work__body">
          <div className="work__list" role="tablist" aria-label={content.work.listLabel}>
            {content.work.items.map((entry, index) => (
              <button
                key={entry.title}
                type="button"
                role="tab"
                id={`work-tab-${index}`}
                aria-selected={index === active}
                aria-controls="work-panel"
                className={index === active ? 'work__tab work__tab--active' : 'work__tab'}
                onClick={() => setActive(index)}
              >
                
                {entry.title}
              </button>
            ))}
          </div>
          <div className="work__panel" role="tabpanel" id="work-panel" aria-labelledby={`work-tab-${active}`}>
            <div className="work__photo" key={item.scene}>
              <Scene name={item.scene} />
            </div>
            <p className="work__caption">{item.text}</p>
          </div>
        </div>
      </div>
    </section>
  )
}

function Campaigns({ content }: { content: HomeContent }) {
  const { formatNumber, formatMoney, formatDate, formatPercent } = useLanguage()
  const copy = content.campaigns

  return (
    <section className="campaigns" id="campaigns">
      <div className="wrap">
        <Reveal className="section-head section-head--row">
          <h2 className="section-head__title">{copy.title}</h2>
          <a className="link-arrow" href="#campaigns">
            {copy.all}
          </a>
        </Reveal>
        <div className="campaigns__grid">
          {copy.items.map((item, index) => (
            <Reveal as="article" key={item.id} className="campaign" delay={index * 90}>
              <div className="campaign__photo">
                <Scene name={item.scene} />
                <span className="campaign__badge">{item.type}</span>
              </div>
              <div className="campaign__body">
                <p className="campaign__meta">
                  {item.status} · {item.place} · {formatDate(item.date)}
                </p>
                <h3 className="campaign__title">{item.title}</h3>
                <p className="campaign__text">{item.text}</p>
                <p className="campaign__raised">
                  <strong>{formatMoney(item.raised)}</strong> {copy.raised} {formatMoney(item.goal)}
                </p>
                <Progress
                  value={item.raised}
                  max={item.goal}
                  label={item.title}
                  caption={copy.funded}
                  formatPercent={formatPercent}
                />
                <dl className="campaign__facts">
                  <div>
                    <dt>{copy.reached}</dt>
                    <dd>{formatNumber(item.reached)}</dd>
                  </div>
                  <div>
                    <dt>{copy.affected}</dt>
                    <dd>{formatNumber(item.affected)}</dd>
                  </div>
                </dl>
                <div className="campaign__actions">
                  <Link className="button button--accent" to={`/donate?campaign=${item.id}`}>
                    {copy.donate}
                  </Link>
                  <a className="link-arrow" href="#stories">
                    {copy.details}
                  </a>
                </div>
              </div>
            </Reveal>
          ))}
        </div>
      </div>
    </section>
  )
}

function Goals({ content }: { content: HomeContent }) {
  return (
    <section className="goals" id="goals">
      <div className="wrap">
        <Reveal className="section-head">
          <h2 className="section-head__title section-head__title--light">{content.goals.title}</h2>
          <p className="section-head__text section-head__text--light">{content.goals.text}</p>
        </Reveal>
        <div className="goals__grid">
          {content.goals.items.map((goal, index) => (
            <Reveal as="article" key={goal.title} className="goal" delay={index * 90}>
              <div className="goal__photos">
                <div className="goal__photo goal__photo--back">
                  <Scene name={goal.scenes[0]} />
                </div>
                <div className="goal__photo goal__photo--front">
                  <Scene name={goal.scenes[1]} />
                </div>
              </div>
              <p className="goal__proof">{goal.proof}</p>
              <h3 className="goal__title">{goal.title}</h3>
              <p className="goal__text">{goal.text}</p>
            </Reveal>
          ))}
        </div>
      </div>
    </section>
  )
}

function Voices({ content }: { content: HomeContent }) {
  const [index, setIndex] = useState(0)
  const items = content.voices.items
  const item = items[index]

  return (
    <section className="voices" id="stories">
      <div className="wrap">
        <Reveal className="section-head">
          <h2 className="section-head__title">{content.voices.title}</h2>
          <p className="section-head__text">{content.voices.text}</p>
        </Reveal>
        <div className="voices__body">
          <figure className="voices__quote" key={index}>
            <blockquote>{item.quote}</blockquote>
            <figcaption>{item.who}</figcaption>
            <div className="voices__controls">
              <button
                type="button"
                className="round-button"
                aria-label={content.voices.previous}
                onClick={() => setIndex((index - 1 + items.length) % items.length)}
              >
                <span aria-hidden="true" className="round-button__arrow round-button__arrow--previous" />
              </button>
              <button
                type="button"
                className="round-button"
                aria-label={content.voices.next}
                onClick={() => setIndex((index + 1) % items.length)}
              >
                <span aria-hidden="true" className="round-button__arrow" />
              </button>
            </div>
          </figure>
          <div className="voices__photo" key={item.scene + index}>
            <Scene name={item.scene} />
          </div>
        </div>
      </div>
    </section>
  )
}

function Updates({ content }: { content: HomeContent }) {
  const { formatDate } = useLanguage()
  const copy = content.updates

  return (
    <section className="updates">
      <div className="wrap">
        <Reveal className="section-head section-head--row">
          <h2 className="section-head__title">{copy.title}</h2>
          <a className="link-arrow" href="#stories">
            {copy.all}
          </a>
        </Reveal>
        <div className="updates__grid">
          {copy.items.map((item, index) => (
            <Reveal as="article" key={item.title} className="update" delay={(index % 3) * 90}>
              <div className="update__photo">
                <Scene name={item.scene} />
              </div>
              <p className="update__meta">
                {formatDate(item.date)} · {item.from}
              </p>
              <h3 className="update__title">{item.title}</h3>
              <p className="update__text">{item.text}</p>
              <p className="update__place">{item.place}</p>
              <a className="link-arrow" href="#stories">
                {copy.read}
              </a>
            </Reveal>
          ))}
        </div>
      </div>
    </section>
  )
}

function Wall({ content }: { content: HomeContent }) {
  return (
    <section className="wall">
      <Marquee items={[content.ticker]} />
      <div className="wrap">
        <Reveal className="section-head section-head--row">
          <div>
            <h2 className="section-head__title section-head__title--light">{content.wall.title}</h2>
            <p className="section-head__text section-head__text--light">{content.wall.text}</p>
          </div>
          <Link className="button button--accent button--lg" to="/donate">
            {content.wall.cta}
          </Link>
        </Reveal>
      </div>
      <div className="wall__quotes">
        <Marquee items={content.wall.items} slow />
      </div>
    </section>
  )
}

function Footer({ content }: { content: HomeContent }) {
  const copy = content.footer
  const [email, setEmail] = useState('')
  const [status, setStatus] = useState<'idle' | 'error' | 'done'>('idle')

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const valid = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())
    setStatus(valid ? 'done' : 'error')
    if (valid) setEmail('')
  }

  return (
    <footer className="site-footer" id="contact">
      <div className="wrap site-footer__grid">
        <div className="site-footer__intro">
          <img className="site-footer__logo" src="/brand/sanad-logo-cream.png" alt={content.brand} />
          <p className="site-footer__text">{copy.text}</p>
          <form className="subscribe" onSubmit={handleSubmit} noValidate>
            <label className="subscribe__label" htmlFor="subscribe-email">
              {copy.subscribeTitle}
            </label>
            <div className="subscribe__row">
              <input
                id="subscribe-email"
                className="subscribe__input"
                type="email"
                dir="ltr"
                value={email}
                placeholder={copy.emailPlaceholder}
                aria-label={copy.emailLabel}
                aria-invalid={status === 'error'}
                onChange={(event) => {
                  setEmail(event.target.value)
                  setStatus('idle')
                }}
              />
              <button type="submit" className="button button--accent">
                {copy.subscribe}
              </button>
            </div>
            {status === 'error' && (
              <p className="subscribe__message subscribe__message--error" role="alert">
                {copy.invalidEmail}
              </p>
            )}
            {status === 'done' && (
              <p className="subscribe__message" role="status">
                {copy.subscribed}
              </p>
            )}
          </form>
        </div>
        {copy.columns.map((column) => (
          <nav key={column.title} className="site-footer__column" aria-label={column.title}>
            <h3 className="site-footer__heading">{column.title}</h3>
            <ul>
              {column.links.map((link) => (
                <li key={link.id}>
                  <a href={`#${link.id}`}>{link.label}</a>
                </li>
              ))}
            </ul>
          </nav>
        ))}
      </div>
      <div className="wrap site-footer__bottom">
        <p>{copy.rights}</p>
        <p className="site-footer__legal">
          <a href="#contact">{copy.privacy}</a>
          <a href="#contact">{copy.accessibility}</a>
        </p>
      </div>
    </footer>
  )
}

export function HomePage() {
  const { language, direction } = useLanguage()
  const content = homeContent[language]

  return (
    <div className="site" dir={direction} lang={language}>
      <SiteHeader />
      <main>
        <Hero content={content} />
        <Impact content={content} />
        <Partners content={content} />
        <Work content={content} />
        <Campaigns content={content} />
        <Goals content={content} />
        <Voices content={content} />
        <Updates content={content} />
        <Wall content={content} />
      </main>
      <Footer content={content} />
      <Coin3D />
    </div>
  )
}
