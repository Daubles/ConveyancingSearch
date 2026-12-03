import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { searchConveyancers } from '../api/searchConveyancers.ts'
import { ConveyancerGrid } from '../components/ConveyancerGrid.tsx'
import { SearchForm } from '../components/SearchForm.tsx'
import type { ConveyancerSummary } from '../types/conveyancerSummary.ts'
import styles from './SearchResultsPage.module.css'

type SearchOutcome =
    | { search: string; status: 'error'; message: string }
    | { search: string; status: 'success'; conveyancers: ConveyancerSummary[] }

export function SearchResultsPage() {
    const [searchParams] = useSearchParams()
    const city = searchParams.get('city') ?? ''
    const neighbourhood = searchParams.get('neighbourhood') ?? undefined

    const search = searchParams.toString()
    const [outcome, setOutcome] = useState<SearchOutcome | null>(null)

    const results = outcome?.search === search ? outcome : { status: 'loading' as const }

    useEffect(() => {
        if (!city) return

        const controller = new AbortController()

        searchConveyancers(city, neighbourhood, controller.signal)
            .then((conveyancers) => setOutcome({ search, status: 'success', conveyancers }))
            .catch((e: Error) => {
                if (e.name !== 'AbortError') setOutcome({ search, status: 'error', message: e.message })
            })

        // Cancel the request if the user searches again before it returns.
        return () => controller.abort()
    }, [search, city, neighbourhood])

    if (!city) {
        return (
            <section className={styles.page}>
                <p>No search given. <Link to="/">Start a new search</Link>.</p>
            </section>
        )
    }

    return (
        <section className={styles.page}>
            <Link to="/" className={styles.backLink}>← New search</Link>

            <SearchForm
                key={search}
                initialCity={city}
                initialNeighbourhood={neighbourhood}
                compact
                className={styles.searchBar}
            />

            <h2>Conveyancers in {neighbourhood ? `${splitWords(neighbourhood)}, ${city}` : city}</h2>

            {results.status === 'loading' && <p className="muted" role="status">Searching…</p>}

            {results.status === 'error' && <p role="alert" className="error">{results.message}</p>}

            {results.status === 'success' && (
                results.conveyancers.length === 0
                    ? <p>No conveyancers found for this area.</p>
                    : <>
                        <p className="muted">{results.conveyancers.length} results</p>
                        <ConveyancerGrid conveyancers={results.conveyancers} />
                    </>
            )}
        </section>
    )
}

// "CamdenTown" -> "Camden Town", matching the API's display labels.
function splitWords(value: string) {
    return value.replace(/(?<!^)(?=[A-Z])/g, ' ')
}
