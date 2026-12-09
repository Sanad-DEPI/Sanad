/** Short, readable reference for a long case or family id (full id stays in the link). */
export function shortId(id: string): string {
  return id.length > 8 ? id.slice(0, 8) : id
}
