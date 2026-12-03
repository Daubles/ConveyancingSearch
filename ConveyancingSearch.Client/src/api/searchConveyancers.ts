import type { ConveyancerSummary } from '../types/conveyancerSummary.ts'
import { getJson } from './getJson.ts'

export function searchConveyancers(
    city: string,
    neighbourhood?: string,
    signal?: AbortSignal,
): Promise<ConveyancerSummary[]> {
    const params = new URLSearchParams({ city })
    if (neighbourhood) params.set('neighbourhood', neighbourhood)

    return getJson(`/api/search/all?${params}`, signal)
}
