import { useEffect, useRef } from 'react'
import {
  ACESFilmicToneMapping,
  CanvasTexture,
  CircleGeometry,
  Color,
  DirectionalLight,
  Group,
  LatheGeometry,
  Mesh,
  MeshStandardMaterial,
  PerspectiveCamera,
  PMREMGenerator,
  Scene,
  Vector2,
  WebGLRenderer,
} from 'three'
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js'
import { buildStops, poseAt, type CoinPose, type CoinSlot, type CoinStop } from './coinPath'

interface CoinSceneProps {
  onUnsupported: () => void
}

const cameraDistance = 6
const cameraFov = 30
const halfThickness = 0.09
const textureSize = 1024

function drawFace(): HTMLCanvasElement {
  const canvas = document.createElement('canvas')
  canvas.width = textureSize
  canvas.height = textureSize
  const context = canvas.getContext('2d')
  if (context) {
    context.fillStyle = '#000'
    context.fillRect(0, 0, textureSize, textureSize)
    context.strokeStyle = '#fff'
    context.lineWidth = textureSize * 0.012
    context.beginPath()
    context.arc(textureSize / 2, textureSize / 2, textureSize * 0.46, 0, Math.PI * 2)
    context.stroke()
  }
  return canvas
}

function createCoinGeometry(): LatheGeometry {
  const profile = [
    [0, halfThickness],
    [0.8, halfThickness],
    [0.84, halfThickness + 0.03],
    [0.96, halfThickness + 0.03],
    [1, halfThickness],
    [1, -halfThickness],
    [0.96, -halfThickness - 0.03],
    [0.84, -halfThickness - 0.03],
    [0.8, -halfThickness],
    [0, -halfThickness],
  ]
    .map(([radius, height]) => new Vector2(radius, height))
    .reverse()

  return new LatheGeometry(profile, 128)
}

function readStops(): CoinStop[] {
  const slots: CoinSlot[] = Array.from(document.querySelectorAll<HTMLElement>('[data-coin-slot]'))
    .map((element) => {
      const rect = element.getBoundingClientRect()
      return {
        x: rect.left + window.scrollX + rect.width / 2,
        y: rect.top + window.scrollY + rect.height / 2,
        width: rect.width,
      }
    })
    .filter((slot) => slot.width > 0)

  const width = document.documentElement.clientWidth
  const height = window.innerHeight
  const maxScroll = Math.max(document.documentElement.scrollHeight - height, 1)

  return buildStops(slots, { width, height, maxScroll })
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
    let stops: CoinStop[] = []
    let target: CoinPose = { x: 0, y: 0, size: 0, spin: 0, tilt: 0 }
    let current: CoinPose = { ...target }
    let ready = false

    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2))
    renderer.toneMapping = ACESFilmicToneMapping

    const scene = new Scene()
    const camera = new PerspectiveCamera(cameraFov, 1, 0.1, 50)
    camera.position.z = cameraDistance

    const pmrem = new PMREMGenerator(renderer)
    const environment = new RoomEnvironment()
    const environmentTexture = pmrem.fromScene(environment, 0.04).texture
    scene.environment = environmentTexture

    const key = new DirectionalLight(new Color(1, 0.95, 0.85), 1.6)
    key.position.set(-2, 3, 4)
    scene.add(key)

    const gold = new Color(getComputedStyle(document.documentElement).getPropertyValue('--color-accent').trim() || '#cfa02c')
    const bodyMaterial = new MeshStandardMaterial({ color: gold, metalness: 1, roughness: 0.26 })

    const faceTexture = new CanvasTexture(drawFace())
    const faceMaterial = new MeshStandardMaterial({
      color: gold,
      metalness: 1,
      roughness: 0.26,
      bumpMap: faceTexture,
      bumpScale: 3,
    })

    const bodyGeometry = createCoinGeometry()
    const faceGeometry = new CircleGeometry(0.8, 96)

    const body = new Mesh(bodyGeometry, bodyMaterial)
    const front = new Mesh(faceGeometry, faceMaterial)
    front.rotation.x = -Math.PI / 2
    front.position.y = halfThickness + 0.0015
    const back = new Mesh(faceGeometry, faceMaterial)
    back.rotation.x = Math.PI / 2
    back.position.y = -halfThickness - 0.0015

    const coin = new Group()
    coin.add(body, front, back)
    coin.rotation.x = Math.PI / 2

    const pivot = new Group()
    pivot.add(coin)
    scene.add(pivot)

    const halfHeight = Math.tan((cameraFov * Math.PI) / 360) * cameraDistance

    const applyPose = () => {
      const halfWidth = halfHeight * camera.aspect
      pivot.position.set(current.x * halfWidth, current.y * halfHeight, 0)
      pivot.scale.setScalar(Math.max(current.size * halfHeight, 0.0001))
      pivot.rotation.set(current.tilt, current.spin, 0)
    }

    const draw = () => {
      frame = 0
      if (disposed) {
        return
      }

      let moving = false
      const keys: (keyof CoinPose)[] = ['x', 'y', 'size', 'spin', 'tilt']
      for (const name of keys) {
        const difference = target[name] - current[name]
        if (Math.abs(difference) > 0.0005) {
          current[name] += difference * 0.22
          moving = true
        } else {
          current[name] = target[name]
        }
      }

      applyPose()
      renderer.render(scene, camera)

      if (moving) {
        frame = window.requestAnimationFrame(draw)
      }
    }

    const schedule = () => {
      if (frame === 0 && !disposed) {
        frame = window.requestAnimationFrame(draw)
      }
    }

    const updateTarget = () => {
      if (stops.length === 0) {
        return
      }
      target = poseAt(stops, window.scrollY)
      if (!ready) {
        current = { ...target }
        ready = true
      }
      schedule()
    }

    const resize = () => {
      const width = document.documentElement.clientWidth
      const height = window.innerHeight
      renderer.setSize(width, height, false)
      camera.aspect = width / height
      camera.updateProjectionMatrix()
      stops = readStops()
      updateTarget()
    }

    resize()
    window.addEventListener('scroll', updateTarget, { passive: true })
    window.addEventListener('resize', resize)
    const observer = typeof ResizeObserver === 'function' ? new ResizeObserver(resize) : null
    observer?.observe(document.body)

    return () => {
      disposed = true
      if (frame !== 0) {
        window.cancelAnimationFrame(frame)
      }
      window.removeEventListener('scroll', updateTarget)
      window.removeEventListener('resize', resize)
      observer?.disconnect()
      bodyGeometry.dispose()
      faceGeometry.dispose()
      bodyMaterial.dispose()
      faceMaterial.dispose()
      faceTexture.dispose()
      environmentTexture.dispose()
      environment.dispose()
      pmrem.dispose()
      renderer.dispose()
    }
  }, [onUnsupported])

  return <canvas ref={canvasRef} className="coin-canvas" aria-hidden="true" />
}
