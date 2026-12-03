import type { SearchOptions } from '../types/searchOptions.ts'
import { getJson } from './getJson.ts'

export function getSearchOptions(signal?: AbortSignal): Promise<SearchOptions> {
    return getJson('/api/search/options', signal)
}
