import type { ar } from './ar'

export type Translations = typeof ar

type Leaves<T, P extends string = ''> = {
  [K in keyof T & string]: T[K] extends string ? `${P}${K}` : Leaves<T[K] & object, `${P}${K}.`>
}[keyof T & string]

export type TranslationKey = Leaves<Translations>
