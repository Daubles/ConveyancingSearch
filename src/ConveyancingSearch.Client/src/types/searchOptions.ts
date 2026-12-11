// Mirrors SearchOptionsDto: `value` is what the API expects, `label` is what users see.
export interface SearchOption {
    value: string
    label: string
}

export interface SearchOptions {
    cities: SearchOption[]
    londonNeighbourhoods: SearchOption[]
    /** Each city counts as one location, except London, which counts once per chosen neighbourhood. */
    maxLocationsPerSearch: number
}

/** London has no city-wide results page, so at least one neighbourhood must be chosen. */
export const LONDON = 'London'

/** The cities and London neighbourhoods a search covers, as kept in the results page URL. */
export interface LocationSelection {
    cities: string[]
    neighbourhoods: string[]
}

export function toSearchParams({ cities, neighbourhoods }: LocationSelection): URLSearchParams {
    const params = new URLSearchParams()
    cities.forEach((c) => params.append('cities', c))
    // Neighbourhoods only apply to London; the API rejects them otherwise.
    if (cities.includes(LONDON)) neighbourhoods.forEach((n) => params.append('neighbourhoods', n))
    return params
}

export function fromSearchParams(params: URLSearchParams): LocationSelection {
    return { cities: params.getAll('cities'), neighbourhoods: params.getAll('neighbourhoods') }
}

/** How many separate locations the API will search, matching its cap. */
export function countLocations({ cities, neighbourhoods }: LocationSelection): number {
    const otherCities = cities.filter((c) => c !== LONDON).length
    return otherCities + (cities.includes(LONDON) ? neighbourhoods.length : 0)
}
