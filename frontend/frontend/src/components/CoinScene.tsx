import { useEffect, useRef } from 'react'
import {
  ACESFilmicToneMapping,
  CanvasTexture,
  Color,
  CylinderGeometry,
  DirectionalLight,
  DoubleSide,
  Group,
  LatheGeometry,
  Mesh,
  MeshBasicMaterial,
  MeshStandardMaterial,
  PerspectiveCamera,
  PlaneGeometry,
  PMREMGenerator,
  Scene,
  Vector2,
  WebGLRenderer,
} from 'three'
import {
  easeInOutQuart,
  mixPose,
  slotPose,
  StationQueue,
  stationAt,
  stationTriggers,
  type CoinPose,
  type CoinSlot,
  type CoinViewport,
} from './coinPath'

interface CoinSceneProps {
  onUnsupported: () => void
}

const cameraDistance = 6
const cameraFov = 30
const coreHalf = 0.09
const rimHalf = 0.12
const textureSize = 1536
const reedCount = 90

function readColor(name: string, fallback: string): Color {
  const value = getComputedStyle(document.documentElement).getPropertyValue(name).trim()
  return new Color(value || fallback)
}

type FaceKind = 'front' | 'back'

function paintFace(canvas: HTMLCanvasElement, kind: FaceKind) {
  const context = canvas.getContext('2d')
  if (!context) {
    return
  }

  const center = textureSize / 2
  context.fillStyle = '#000'
  context.fillRect(0, 0, textureSize, textureSize)
  context.strokeStyle = '#fff'
  context.fillStyle = '#fff'
  context.lineWidth = textureSize * 0.012
  context.beginPath()
  context.arc(center, center, textureSize * 0.45, 0, Math.PI * 2)
  context.stroke()
  context.lineWidth = textureSize * 0.006
  context.beginPath()
  context.arc(center, center, textureSize * 0.4, 0, Math.PI * 2)
  context.stroke()

  context.textAlign = 'center'
  context.textBaseline = 'middle'
  if (kind === 'front') {
    context.font = `700 ${textureSize * 0.085}px "Readex Pro", sans-serif`
    context.letterSpacing = `${textureSize * 0.014}px`
    context.fillText('SANAD', center + textureSize * 0.007, center)
  } else {
    context.font = `600 ${textureSize * 0.15}px "El Messiri", "Readex Pro", sans-serif`
    context.fillText('سند', center, center + textureSize * 0.008)
  }
}

function blurPass(input: Float32Array, output: Float32Array, width: number, height: number, radius: number, horizontal: boolean) {
  const length = horizontal ? width : height
  const lines = horizontal ? height : width
  const stride = horizontal ? 1 : width
  const lineStride = horizontal ? width : 1
  const size = radius * 2 + 1

  for (let line = 0; line < lines; line += 1) {
    const base = line * lineStride
    let sum = 0
    for (let offset = -radius; offset <= radius; offset += 1) {
      sum += input[base + Math.min(Math.max(offset, 0), length - 1) * stride]
    }
    for (let index = 0; index < length; index += 1) {
      output[base + index * stride] = sum / size
      const add = Math.min(index + radius + 1, length - 1)
      const remove = Math.max(index - radius, 0)
      sum += input[base + add * stride] - input[base + remove * stride]
    }
  }
}

function smoothFace(canvas: HTMLCanvasElement) {
  const context = canvas.getContext('2d')
  if (!context) {
    return
  }

  const { width, height } = canvas
  const image = context.getImageData(0, 0, width, height)
  const source = new Float32Array(width * height)
  const scratch = new Float32Array(width * height)
  for (let index = 0; index < source.length; index += 1) {
    source[index] = image.data[index * 4]
  }

  for (let round = 0; round < 2; round += 1) {
    blurPass(source, scratch, width, height, 3, true)
    blurPass(scratch, source, width, height, 3, false)
  }

  for (let index = 0; index < source.length; index += 1) {
    const value = Math.min(Math.max(source[index], 0), 255)
    image.data[index * 4] = value
    image.data[index * 4 + 1] = value
    image.data[index * 4 + 2] = value
  }
  context.putImageData(image, 0, 0)
}

function createFaceTexture(): CanvasTexture {
  const canvas = document.createElement('canvas')
  canvas.width = textureSize
  canvas.height = textureSize
  return new CanvasTexture(canvas)
}

function createStudioEnvironment(): Scene {
  const studio = new Scene()
  studio.background = new Color(0.04, 0.045, 0.04)
  const panels: [number, number, number, number, number, number, string][] = [
    [12, 3, 0, 7, 0, 7, '#ffffff'],
    [3, 12, -7, 0, 2, 5, '#fff1d0'],
    [3, 12, 7, 0, -2, 4, '#dfe9ff'],
    [10, 2, 0, -6, 4, 2.5, '#ffe0a8'],
    [16, 12, 0, 3, 10, 1.6, '#fff4dc'],
    [2, 9, 3, 0, 7, 6, '#ffffff'],
    [2, 9, -3, 0, 7, 5, '#ffffff'],
  ]
  for (const [width, height, x, y, z, intensity, color] of panels) {
    const panel = new Mesh(
      new PlaneGeometry(width, height),
      new MeshBasicMaterial({ color: new Color(color).multiplyScalar(intensity), side: DoubleSide }),
    )
    panel.position.set(x, y, z)
    panel.lookAt(0, 0, 0)
    studio.add(panel)
  }
  return studio
}

function createRimGeometry(): LatheGeometry {
  const profile = [
    [0.78, -rimHalf],
    [0.97, -rimHalf],
    [1, -rimHalf + 0.03],
    [1, rimHalf - 0.03],
    [0.97, rimHalf],
    [0.78, rimHalf],
  ].map(([radius, height]) => new Vector2(radius, height))

  return new LatheGeometry(profile, 192)
}

function createReedGeometry(): CylinderGeometry {
  const radialSegments = reedCount * 2
  const geometry = new CylinderGeometry(1.004, 1.004, (rimHalf - 0.03) * 2, radialSegments, 1, true)
  const position = geometry.getAttribute('position')
  for (let index = 0; index < position.count; index += 1) {
    if (index % (radialSegments + 1) % 2 === 1) {
      position.setX(index, position.getX(index) * 1.014)
      position.setZ(index, position.getZ(index) * 1.014)
    }
  }
  geometry.computeVertexNormals()
  return geometry
}

function readLayout(): { slots: CoinSlot[]; viewport: CoinViewport } {
  const slots = Array.from(document.querySelectorAll<HTMLElement>('[data-coin-slot]'))
    .map((element) => {
      const rect = element.getBoundingClientRect()
      return {
        x: rect.left + window.scrollX + rect.width / 2,
        y: rect.top + window.scrollY + rect.height / 2,
        width: rect.width,
      }
    })
    .filter((slot) => slot.width > 0)

  const height = window.innerHeight
  return {
    slots,
    viewport: {
      width: document.documentElement.clientWidth,
      height,
      maxScroll: Math.max(document.documentElement.scrollHeight - height, 1),
    },
  }
}

export default function CoinScene({ onUnsupported }: CoinSceneProps) {
  const canvasRef = useRef<HTMLCanvasElement>(null)

  useEffect(() => {
    const canvas = canvasRef.current
    if (!canvas) {
      return
    }

    let renderer: WebGLRenderer
    try {
      renderer = new WebGLRenderer({ canvas, alpha: true, antialias: true, powerPreference: 'low-power' })
    } catch {
      onUnsupported()
      return
    }

    let disposed = false
    let frame = 0
    let slots: CoinSlot[] = []
    let viewport: CoinViewport = { width: 1, height: 1, maxScroll: 1 }
    let triggers: number[] = []
    const queue = new StationQueue()

    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2))
    renderer.toneMapping = ACESFilmicToneMapping
    renderer.toneMappingExposure = 1.2

    const scene = new Scene()
    const camera = new PerspectiveCamera(cameraFov, 1, 0.1, 50)
    camera.position.z = cameraDistance

    const pmrem = new PMREMGenerator(renderer)
    const environment = createStudioEnvironment()
    const environmentTexture = pmrem.fromScene(environment, 0.04).texture
    scene.environment = environmentTexture
    scene.environmentIntensity = 1.25

    const key = new DirectionalLight(new Color(1, 0.96, 0.9), 1.4)
    key.position.set(-2, 3, 4)
    scene.add(key)

    const gold = readColor('--color-accent', '#cfa02c').lerp(new Color(1, 1, 1), 0.05)
    const silver = readColor('--color-silver', '#cfd4d9')
    const anisotropy = renderer.capabilities.getMaxAnisotropy()

    const frontTexture = createFaceTexture()
    const backTexture = createFaceTexture()
    frontTexture.anisotropy = anisotropy
    backTexture.anisotropy = anisotropy
    frontTexture.center.set(0.5, 0.5)
    frontTexture.rotation = Math.PI / 2
    backTexture.center.set(0.5, 0.5)
    backTexture.rotation = Math.PI / 2

    const silverMaterial = new MeshStandardMaterial({ color: silver, metalness: 1, roughness: 0.12 })
    const reedMaterial = new MeshStandardMaterial({ color: silver, metalness: 1, roughness: 0.16, flatShading: true })
    const goldSide = new MeshStandardMaterial({ color: gold, metalness: 1, roughness: 0.14 })
    const goldFront = new MeshStandardMaterial({
      color: gold,
      metalness: 1,
      roughness: 0.12,
      bumpMap: frontTexture,
      bumpScale: 5,
    })
    const goldBack = new MeshStandardMaterial({
      color: gold,
      metalness: 1,
      roughness: 0.12,
      bumpMap: backTexture,
      bumpScale: 5,
    })

    const rimGeometry = createRimGeometry()
    const reedGeometry = createReedGeometry()
    const coreGeometry = new CylinderGeometry(0.79, 0.79, coreHalf * 2, 160)

    const rim = new Mesh(rimGeometry, silverMaterial)
    const reeds = new Mesh(reedGeometry, reedMaterial)
    const core = new Mesh(coreGeometry, [goldSide, goldFront, goldBack])

    const coin = new Group()
    coin.add(rim, reeds, core)
    coin.rotation.x = Math.PI / 2

    const pivot = new Group()
    pivot.add(coin)
    scene.add(pivot)

    const halfHeight = Math.tan((cameraFov * Math.PI) / 360) * cameraDistance

    const apply = (pose: CoinPose) => {
      const halfWidth = halfHeight * camera.aspect
      pivot.position.set(pose.x * halfWidth, pose.y * halfHeight, 0)
      pivot.scale.setScalar(Math.max(pose.size * halfHeight, 0.0001))
      pivot.rotation.set(pose.tilt, pose.spin, 0)
    }

    const poseFor = (index: number, scrollY: number): CoinPose => {
      const base = slotPose(slots[index], index, scrollY, viewport)
      return {
        ...base,
        spin: base.spin + Math.sin(scrollY * 0.0045) * 0.32,
        tilt: base.tilt + Math.cos(scrollY * 0.003) * 0.08,
      }
    }

    const draw = (now: number) => {
      frame = 0
      if (disposed || slots.length === 0) {
        return
      }

      const scrollY = window.scrollY
      const wanted = stationAt(triggers, scrollY)
      const flight = queue.step(now, wanted)
      const pose =
        flight.from === flight.to
          ? poseFor(flight.from, scrollY)
          : mixPose(poseFor(flight.from, scrollY), poseFor(flight.to, scrollY), easeInOutQuart(flight.progress))

      apply(pose)
      renderer.render(scene, camera)

      if (queue.busy) {
        frame = window.requestAnimationFrame(draw)
      }
    }

    const schedule = () => {
      if (frame === 0 && !disposed) {
        frame = window.requestAnimationFrame(draw)
      }
    }

    const resize = () => {
      const layout = readLayout()
      slots = layout.slots
      viewport = layout.viewport
      triggers = stationTriggers(slots, viewport)
      queue.clamp(slots.length - 1)
      renderer.setSize(viewport.width, viewport.height, false)
      camera.aspect = viewport.width / viewport.height
      camera.updateProjectionMatrix()
      schedule()
    }

    const repaintFaces = () => {
      if (disposed) {
        return
      }
      const front = frontTexture.image as HTMLCanvasElement
      const back = backTexture.image as HTMLCanvasElement
      paintFace(front, 'front')
      smoothFace(front)
      paintFace(back, 'back')
      smoothFace(back)
      frontTexture.needsUpdate = true
      backTexture.needsUpdate = true
      schedule()
    }
    if (document.fonts) {
      Promise.all([
        document.fonts.load('700 40px "Readex Pro"'),
        document.fonts.load('600 40px "El Messiri"', 'سند'),
      ])
        .catch(() => undefined)
        .then(repaintFaces)
    } else {
      repaintFaces()
    }

    resize()
    window.addEventListener('scroll', schedule, { passive: true })
    window.addEventListener('resize', resize)
    const observer = typeof ResizeObserver === 'function' ? new ResizeObserver(resize) : null
    observer?.observe(document.body)

    return () => {
      disposed = true
      if (frame !== 0) {
        window.cancelAnimationFrame(frame)
      }
      window.removeEventListener('scroll', schedule)
      window.removeEventListener('resize', resize)
      observer?.disconnect()
      rimGeometry.dispose()
      reedGeometry.dispose()
      coreGeometry.dispose()
      silverMaterial.dispose()
      reedMaterial.dispose()
      goldSide.dispose()
      goldFront.dispose()
      goldBack.dispose()
      frontTexture.dispose()
      backTexture.dispose()
      environmentTexture.dispose()
      environment.traverse((object) => {
        if (object instanceof Mesh) {
          object.geometry.dispose()
          object.material.dispose()
        }
      })
      pmrem.dispose()
      renderer.dispose()
    }
  }, [onUnsupported])

  return <canvas ref={canvasRef} className="coin-canvas" aria-hidden="true" />
}
