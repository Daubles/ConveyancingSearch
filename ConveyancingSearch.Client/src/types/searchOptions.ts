// Mirrors SearchOptionsDto: `value` is what the API expects, `label` is what users see.
export interface SearchOption {
    value: string
    label: string
}

export interface SearchOptions {
    cities: SearchOption[]
    londonNeighbourhoods: SearchOption[]
}

/** London has no city-wide results page, so a neighbourhood must be chosen. */
export const LONDON = 'London'
