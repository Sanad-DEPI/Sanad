import type { Language } from './languageContext'
import { languageStorageKey } from './languageContext'

function readStoredLanguage(): Language {
  try {
    return window.localStorage.getItem(languageStorageKey) === 'en' ? 'en' : 'ar'
  } catch {
    return 'ar'
  }
}

let current: Language = readStoredLanguage()
const listeners = new Set<() => void>()

function applyToDocument() {
  document.documentElement.lang = current
  document.documentElement.dir = current === 'ar' ? 'rtl' : 'ltr'
  try {
    window.localStorage.setItem(languageStorageKey, current)
  } catch {
    return
  }
}

applyToDocument()

export function getLanguage() {
  return current
}

export function setLanguage(language: Language) {
  if (language === current) return
  current = language
  applyToDocument()
  listeners.forEach((listener) => listener())
}

export function subscribeToLanguage(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}
