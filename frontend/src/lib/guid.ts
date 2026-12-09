const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** True for a canonical case or need id (the endpoints take GUIDs). */
export const isGuid = (value: string) => guid.test(value.trim())
