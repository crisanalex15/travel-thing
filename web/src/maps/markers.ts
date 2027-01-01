/** Eticheta markerului: P pentru plecare, 1…n pentru opriri, S pentru sosire. */
export function markerLabel(index: number, count: number): string {
  if (index === 0) {
    return 'P'
  }
  return index === count - 1 ? 'S' : String(index)
}
