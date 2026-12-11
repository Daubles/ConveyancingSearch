import { useEffect, useMemo, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { searchConveyancers } from '../api/searchConveyancers.ts'
import { ConveyancerGrid } from '../components/ConveyancerGrid.tsx'
import { SearchForm } from '../components/SearchForm.tsx'
import { downloadCsv } from '../lib/csv.ts'
import type { ConveyancerSearchResult } from '../types/conveyancerSummary.ts'
import { countLocations, fromSearchParams } from '../types/searchOptions.ts'
import styles from './SearchResultsPage.module.css'

type SearchOutcome =
    | { search: string; status: 'error'; message: string }
    | { search: string; status: 'success'; result: ConveyancerSearchResult }

export function SearchResultsPage() {
    const [searchParams] = useSearchParams()
    const search = searchParams.toString()
    const selection = useMemo(() => fromSearchParams(new URLSearchParams(search)), [search])
    const locationCount = countLocations(selection)

    const [outcome, setOutcome] = useState<SearchOutcome | null>(null)
    const [newOnly, setNewOnly] = useState(false)
    const results = outcome?.search === search ? outcome : { status: 'loading' as const }

    const all = results.status === 'success' ? results.result.conveyancers : []
    const newCount = all.filter((c) => c.isNew).length
    // Only filter while there's something new, so the toggle can't leave an empty table after a re-search
    const filtering = newOnly && newCount > 0
    const shown = filtering ? all.filter((c) => c.isNew) : all

    useEffect(() => {
        if (selection.cities.length === 0) return

        const controller = new AbortController()

        searchConveyancers(selection, controller.signal)
            .then((result) => setOutcome({ search, status: 'success', result }))
            .catch((e: Error) => {
                if (e.name !== 'AbortError') setOutcome({ search, status: 'error', message: e.message })
            })

        // Cancel the request if the user searches again before it returns.
        return () => controller.abort()
    }, [search, selection])

    if (selection.cities.length === 0) {
        return (
            <section className={styles.page}>
                <p>No search given. <Link to="/">Start a new search</Link>.</p>
            </section>
        )
    }

    return (
        <section className={styles.page}>
            <Link to="/" className={styles.backLink}>← New search</Link>

            <details className={styles.editSearch}>
                <summary>Edit locations</summary>
                <SearchForm key={search} initialSelection={selection} className={styles.searchForm} />
            </details>

            <h2>
                Conveyancers in {locationCount} {locationCount === 1 ? 'location' : 'locations'}
            </h2>

            {results.status === 'loading' && (
                <p className="muted" role="status">
                    Searching {locationCount} {locationCount === 1 ? 'location' : 'locations'}…
                </p>
            )}

            {results.status === 'error' && <p role="alert" className="error">{results.message}</p>}

            {results.status === 'success' && (
                <>
                    {results.result.failedLocations.length > 0 && (
                        <p role="alert" className="error">
                            Couldn't search {results.result.failedLocations.map((l) => l.location).join(', ')}.
                            The other results are below; try again later for the rest.
                        </p>
                    )}

                    {results.result.conveyancers.length === 0
                        ? <p>No conveyancers found for these locations.</p>
                        : <>
                            <div className={styles.toolbar}>
                                <label className={styles.toggle}>
                                    <input
                                        type="checkbox"
                                        checked={filtering}
                                        disabled={newCount === 0}
                                        onChange={(e) => setNewOnly(e.target.checked)}
                                    />
                                    New solicitors only ({newCount})
                                    {/* Also true in a location's first recorded week, when there's nothing to compare with */}
                                    {newCount === 0 && <span className={styles.hint}>none since earlier weeks</span>}
                                </label>

                                <span className="muted" role="status">
                                    {filtering ? `${shown.length} of ${all.length} results` : `${all.length} results`}
                                </span>

                                <div className={styles.downloads}>
                                    {filtering && (
                                        <button
                                            type="button"
                                            className={styles.download}
                                            onClick={() => downloadCsv(shown, csvFileName(selection, 'new'))}
                                        >
                                            Download new ({shown.length}) CSV
                                        </button>
                                    )}
                                    <button
                                        type="button"
                                        className={styles.download}
                                        onClick={() => downloadCsv(all, csvFileName(selection, 'all'))}
                                    >
                                        Download all ({all.length}) CSV
                                    </button>
                                </div>
                            </div>
                            <ConveyancerGrid conveyancers={shown} />
                        </>}
                </>
            )}
        </section>
    )
}

// e.g. "conveyancers-leeds-london-new-2026-12-11.csv"
function csvFileName({ cities }: { cities: string[] }, scope: 'new' | 'all') {
    const places = cities.length <= 3 ? cities.join('-').toLowerCase() : `${cities.length}-cities`
    return `conveyancers-${places}-${scope}-${new Date().toISOString().slice(0, 10)}.csv`
}
