import type { ConveyancerSearchResult } from '../types/conveyancerSummary.ts'
import { toSearchParams, type LocationSelection } from '../types/searchOptions.ts'
import { getJson } from './getJson.ts'

export function searchConveyancers(selection: LocationSelection, signal?: AbortSignal): Promise<ConveyancerSearchResult> {
    return getJson(`/api/search?${toSearchParams(selection)}`, signal)
}
