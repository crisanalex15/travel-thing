/** Încetinește spre final, ca cifrele să se „așeze” pe valoarea nouă. */
export const easeOutCubic = (t: number) => 1 - (1 - t) ** 3
