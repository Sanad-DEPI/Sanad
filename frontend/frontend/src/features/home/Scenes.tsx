import { useId, type ReactNode } from 'react'
import type { SceneName } from './homeContent'

interface PalmProps {
  x: number
  y: number
  scale?: number
}

function Palm({ x, y, scale = 1 }: PalmProps) {
  return (
    <g transform={`translate(${x} ${y}) scale(${scale})`}>
      <path className="scene__stroke scene__stroke--deep" d="M0 0 C 6 -40 4 -80 12 -126" fill="none" strokeWidth="7" strokeLinecap="round" />
      <g className="scene__fill scene__fill--deep" transform="translate(12 -126)">
        <path d="M0 0 C -22 -34 -66 -38 -88 -8 C -56 -22 -26 -18 0 0Z" />
        <path d="M0 0 C 22 -34 66 -38 88 -8 C 56 -22 26 -18 0 0Z" />
        <path d="M0 0 C -30 -8 -64 8 -78 38 C -52 18 -26 12 0 0Z" />
        <path d="M0 0 C 30 -8 64 8 78 38 C 52 18 26 12 0 0Z" />
        <path d="M0 0 C -6 -30 -2 -58 14 -76 C 12 -50 8 -24 0 0Z" />
      </g>
    </g>
  )
}

interface PyramidProps {
  x: number
  y: number
  width: number
  height: number
}

function Pyramid({ x, y, width, height }: PyramidProps) {
  const peak = x + width / 2
  return (
    <g>
      <polygon className="scene__fill scene__fill--gold" points={`${x},${y} ${peak},${y - height} ${x + width},${y}`} />
      <polygon className="scene__fill scene__fill--deep" opacity="0.28" points={`${peak},${y - height} ${x + width},${y} ${peak - width * 0.04},${y}`} />
    </g>
  )
}

interface DuneProps {
  y: number
  tone: 'primary' | 'secondary' | 'deep' | 'gold' | 'cream'
  opacity?: number
  seed?: number
}

function Dune({ y, tone, opacity = 1, seed = 0 }: DuneProps) {
  const a = 90 + seed * 40
  const b = 160 - seed * 30
  return (
    <path
      className={`scene__fill scene__fill--${tone}`}
      opacity={opacity}
      d={`M0 ${y} C 160 ${y - a} 300 ${y + 10} 460 ${y - b * 0.4} S 700 ${y - a * 0.7} 800 ${y - 10} L800 620 L0 620Z`}
    />
  )
}

interface SunProps {
  x: number
  y: number
  r: number
  tone?: 'gold' | 'cream'
}

function Sun({ x, y, r, tone = 'gold' }: SunProps) {
  return (
    <g>
      <circle className={`scene__fill scene__fill--${tone}`} cx={x} cy={y} r={r * 1.7} opacity="0.14" />
      <circle className={`scene__fill scene__fill--${tone}`} cx={x} cy={y} r={r * 1.3} opacity="0.22" />
      <circle className={`scene__fill scene__fill--${tone}`} cx={x} cy={y} r={r} />
    </g>
  )
}

interface FeluccaProps {
  x: number
  y: number
  scale?: number
}

function Felucca({ x, y, scale = 1 }: FeluccaProps) {
  return (
    <g transform={`translate(${x} ${y}) scale(${scale})`}>
      <path className="scene__fill scene__fill--cream" d="M0 -118 L0 -6 L92 -6 C 70 -50 38 -92 0 -118Z" />
      <path className="scene__fill scene__fill--cream" opacity="0.7" d="M-8 -96 L-8 -6 L-62 -6 C -48 -40 -30 -72 -8 -96Z" />
      <rect className="scene__fill scene__fill--deep" x="-3" y="-124" width="5" height="124" />
      <path className="scene__fill scene__fill--deep" d="M-84 0 L 112 0 C 96 22 70 28 40 28 L -40 28 C -66 26 -80 14 -84 0Z" />
    </g>
  )
}

interface HouseProps {
  x: number
  y: number
  width: number
  height: number
  tone?: 'cream' | 'gold' | 'primary'
  dome?: boolean
}

function House({ x, y, width, height, tone = 'cream', dome = false }: HouseProps) {
  return (
    <g>
      <rect className={`scene__fill scene__fill--${tone}`} x={x} y={y - height} width={width} height={height} />
      {dome && (
        <path className={`scene__fill scene__fill--${tone}`} d={`M${x} ${y - height} Q ${x + width / 2} ${y - height - width * 0.5} ${x + width} ${y - height}Z`} />
      )}
      <rect className="scene__fill scene__fill--deep" x={x + width * 0.4} y={y - height * 0.55} width={width * 0.2} height={height * 0.55} rx="3" />
      <rect className="scene__fill scene__fill--deep" opacity="0.5" x={x + width * 0.12} y={y - height * 0.8} width={width * 0.14} height={height * 0.18} />
    </g>
  )
}

function Stars({ count = 18 }: { count?: number }) {
  const items = Array.from({ length: count }, (_, index) => ({
    x: (index * 137) % 780 + 10,
    y: (index * 71) % 200 + 20,
    r: 1 + (index % 3) * 0.7,
  }))
  return (
    <g className="scene__fill scene__fill--cream" opacity="0.7">
      {items.map((star) => (
        <circle key={`${star.x}-${star.y}`} cx={star.x} cy={star.y} r={star.r} />
      ))}
    </g>
  )
}

function River({ y }: { y: number }) {
  return (
    <g>
      <rect className="scene__fill scene__fill--secondary" x="0" y={y} width="800" height={620 - y} opacity="0.85" />
      <g className="scene__stroke scene__stroke--cream" opacity="0.35" fill="none" strokeWidth="2" strokeLinecap="round">
        <path d={`M60 ${y + 30} q 30 -8 60 0 t 60 0`} />
        <path d={`M300 ${y + 52} q 30 -8 60 0 t 60 0`} />
        <path d={`M560 ${y + 26} q 30 -8 60 0 t 60 0`} />
      </g>
    </g>
  )
}

interface FrameProps {
  children: ReactNode
  tone?: 'dark' | 'light' | 'dusk'
}

function Frame({ children, tone = 'dark' }: FrameProps) {
  const id = useId()
  const gradientId = `scene-sky-${id.replace(/:/g, '')}`
  return (
    <svg className="scene" viewBox="0 0 800 600" preserveAspectRatio="xMidYMid slice" role="img" aria-hidden="true" focusable="false">
      <defs>
        <linearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" className={`scene__stop scene__stop--${tone}-start`} />
          <stop offset="1" className={`scene__stop scene__stop--${tone}-end`} />
        </linearGradient>
      </defs>
      <rect width="800" height="620" fill={`url(#${gradientId})`} />
      {children}
    </svg>
  )
}

function HeroScene() {
  return (
    <Frame tone="dusk">
      <Stars />
      <Sun x={560} y={250} r={58} />
      <Pyramid x={90} y={400} width={260} height={190} />
      <Pyramid x={300} y={410} width={190} height={140} />
      <Pyramid x={20} y={420} width={130} height={92} />
      <Dune y={400} tone="secondary" opacity={0.55} seed={0} />
      <River y={470} />
      <Felucca x={560} y={500} scale={0.9} />
      <Felucca x={250} y={540} scale={0.55} />
      <Dune y={540} tone="deep" seed={1} />
      <Palm x={90} y={600} scale={1.5} />
      <Palm x={150} y={610} scale={1.1} />
      <Palm x={720} y={610} scale={1.6} />
    </Frame>
  )
}

function NileScene() {
  return (
    <Frame tone="dusk">
      <Sun x={230} y={230} r={54} />
      <Dune y={360} tone="secondary" opacity={0.6} />
      <River y={380} />
      <Felucca x={520} y={440} scale={1.1} />
      <Felucca x={180} y={500} scale={0.7} />
      <Dune y={560} tone="deep" seed={1} />
      <Palm x={680} y={610} scale={1.4} />
      <Palm x={740} y={610} scale={1} />
    </Frame>
  )
}

function VillageScene() {
  return (
    <Frame tone="light">
      <Sun x={600} y={170} r={44} />
      <Dune y={400} tone="gold" opacity={0.5} />
      <House x={120} y={470} width={130} height={110} tone="cream" dome />
      <House x={300} y={490} width={160} height={140} tone="primary" />
      <House x={520} y={470} width={120} height={100} tone="cream" dome />
      <House x={670} y={500} width={100} height={90} tone="gold" />
      <Dune y={520} tone="secondary" seed={1} />
      <Palm x={70} y={600} scale={1.4} />
      <Palm x={460} y={610} scale={1.2} />
    </Frame>
  )
}

function WaterScene() {
  return (
    <Frame tone="light">
      <Sun x={150} y={160} r={42} />
      <Dune y={380} tone="gold" opacity={0.5} />
      <Dune y={450} tone="secondary" seed={1} opacity={0.9} />
      <g>
        <rect className="scene__fill scene__fill--deep" x="330" y="330" width="26" height="170" rx="6" />
        <rect className="scene__fill scene__fill--deep" x="310" y="310" width="120" height="30" rx="14" />
        <rect className="scene__fill scene__fill--deep" x="418" y="326" width="16" height="62" rx="8" />
        <path className="scene__fill scene__fill--cream" d="M426 400 C 410 428 410 446 426 446 C 442 446 442 428 426 400Z" />
        <ellipse className="scene__fill scene__fill--primary" cx="426" cy="520" rx="110" ry="22" />
        <ellipse className="scene__fill scene__fill--cream" opacity="0.5" cx="426" cy="516" rx="80" ry="12" />
      </g>
      <Palm x={640} y={600} scale={1.5} />
      <Palm x={110} y={610} scale={1.2} />
    </Frame>
  )
}

function ClinicScene() {
  return (
    <Frame tone="dark">
      <Sun x={640} y={160} r={40} tone="cream" />
      <Dune y={420} tone="secondary" opacity={0.5} />
      <rect className="scene__fill scene__fill--cream" x="210" y="270" width="380" height="250" rx="10" />
      <rect className="scene__fill scene__fill--primary" x="210" y="270" width="380" height="36" />
      <rect className="scene__fill scene__fill--deep" x="365" y="410" width="70" height="110" rx="4" />
      <g className="scene__fill scene__fill--deep" opacity="0.55">
        <rect x="240" y="340" width="70" height="56" rx="4" />
        <rect x="490" y="340" width="70" height="56" rx="4" />
      </g>
      <circle className="scene__fill scene__fill--gold" cx="400" cy="340" r="42" />
      <path className="scene__fill scene__fill--deep" d="M388 314 h24 v16 h16 v24 h-16 v16 h-24 v-16 h-16 v-24 h16z" />
      <Dune y={520} tone="deep" seed={1} />
      <Palm x={120} y={610} scale={1.4} />
      <Palm x={700} y={610} scale={1.3} />
    </Frame>
  )
}

function SchoolScene() {
  return (
    <Frame tone="dusk">
      <Sun x={150} y={190} r={46} />
      <Dune y={430} tone="secondary" opacity={0.5} />
      <rect className="scene__fill scene__fill--cream" x="190" y="330" width="420" height="190" />
      <path className="scene__fill scene__fill--gold" d="M170 332 L400 240 L630 332Z" />
      <rect className="scene__fill scene__fill--deep" x="370" y="420" width="60" height="100" rx="4" />
      <g className="scene__fill scene__fill--primary" opacity="0.8">
        <rect x="220" y="380" width="60" height="60" rx="3" />
        <rect x="520" y="380" width="60" height="60" rx="3" />
      </g>
      <rect className="scene__fill scene__fill--deep" x="396" y="196" width="5" height="52" />
      <path className="scene__fill scene__fill--gold" d="M401 198 h44 l-12 12 l12 12 h-44z" />
      <g transform="translate(440 538)">
        <path className="scene__fill scene__fill--gold" d="M0 0 C 30 -14 60 -14 90 0 L90 -34 C 60 -48 30 -48 0 -34Z" />
        <path className="scene__fill scene__fill--cream" d="M90 0 C 120 -14 150 -14 180 0 L180 -34 C 150 -48 120 -48 90 -34Z" />
      </g>
      <Dune y={540} tone="deep" seed={1} />
      <Palm x={90} y={610} scale={1.3} />
      <Palm x={720} y={610} scale={1.5} />
    </Frame>
  )
}

function BuildScene() {
  return (
    <Frame tone="light">
      <Sun x={660} y={150} r={40} />
      <Dune y={430} tone="gold" opacity={0.5} />
      <rect className="scene__fill scene__fill--cream" x="230" y="340" width="320" height="180" />
      <rect className="scene__fill scene__fill--deep" x="370" y="420" width="64" height="100" rx="4" />
      <g className="scene__stroke scene__stroke--primary" fill="none" strokeWidth="6" strokeLinecap="round">
        <path d="M200 520 V250 M570 520 V250 M200 300 H570 M200 400 H570 M200 250 H570" />
        <path d="M200 520 L570 300 M570 520 L200 300" opacity="0.6" />
      </g>
      <g className="scene__fill scene__fill--gold">
        <rect x="190" y="236" width="400" height="14" />
        <rect x="640" y="190" width="10" height="330" />
        <rect x="560" y="190" width="150" height="10" />
        <rect x="574" y="200" width="3" height="60" />
        <rect x="572" y="258" width="30" height="22" />
      </g>
      <Dune y={540} tone="secondary" seed={1} />
      <Palm x={90} y={610} scale={1.3} />
    </Frame>
  )
}

function HarvestScene() {
  return (
    <Frame tone="dusk">
      <Sun x={400} y={230} r={64} />
      <Dune y={360} tone="gold" opacity={0.5} />
      <Dune y={420} tone="secondary" seed={1} opacity={0.9} />
      <g className="scene__stroke scene__stroke--gold" fill="none" strokeWidth="5" strokeLinecap="round">
        {Array.from({ length: 16 }, (_, index) => {
          const x = 40 + index * 48
          return <path key={x} d={`M${x} 560 C ${x - 6} 520 ${x + 6} 490 ${x} 450`} />
        })}
      </g>
      <g className="scene__fill scene__fill--gold">
        {Array.from({ length: 16 }, (_, index) => {
          const x = 40 + index * 48
          return <ellipse key={x} cx={x} cy={444} rx="8" ry="22" />
        })}
      </g>
      <Dune y={570} tone="deep" seed={0} />
      <Palm x={90} y={470} scale={1} />
      <Palm x={700} y={470} scale={1.1} />
    </Frame>
  )
}

const scenes: Record<SceneName, () => ReactNode> = {
  hero: HeroScene,
  nile: NileScene,
  village: VillageScene,
  water: WaterScene,
  clinic: ClinicScene,
  school: SchoolScene,
  build: BuildScene,
  harvest: HarvestScene,
}

export function Scene({ name }: { name: SceneName }) {
  const Component = scenes[name]
  return <Component />
}
