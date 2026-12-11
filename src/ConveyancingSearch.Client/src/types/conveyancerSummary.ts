export interface ConveyancerSummary {
    name: string
    address: string | null
    phoneNumber: string | null
    rating: number | null
    reviewCount: number | null
    isNew: boolean
    city: string
    neighbourhood: string | null
    /** The searched location this listing came from, ready to display, e.g. "Soho, London". */
    location: string
}

/** Mirrors SearchLocationDto. */
export interface SearchLocation {
    city: string
    neighbourhood: string | null
    location: string
}

/** Mirrors ConveyancerSearchResultDto. */
export interface ConveyancerSearchResult {
    conveyancers: ConveyancerSummary[]
    /** Locations that couldn't be searched; the others' results are still returned. */
    failedLocations: SearchLocation[]
}
