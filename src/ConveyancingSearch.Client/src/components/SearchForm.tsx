import { useEffect, useMemo, useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { getSearchOptions } from '../api/getSearchOptions.ts'
import {
    countLocations,
    LONDON,
    toSearchParams,
    type LocationSelection,
    type SearchOptions,
} from '../types/searchOptions.ts'
import styles from './SearchForm.module.css'

interface SearchFormProps {
    initialSelection?: LocationSelection
    className?: string
}

const EMPTY_SELECTION: LocationSelection = { cities: [], neighbourhoods: [] }

export function SearchForm({ initialSelection = EMPTY_SELECTION, className }: SearchFormProps) {
    const navigate = useNavigate()
    const [options, setOptions] = useState<SearchOptions | null>(null)
    const [loadError, setLoadError] = useState<string | null>(null)
    const [cities, setCities] = useState(initialSelection.cities)
    const [neighbourhoods, setNeighbourhoods] = useState(initialSelection.neighbourhoods)

    useEffect(() => {
        const controller = new AbortController()

        getSearchOptions(controller.signal)
            .then(setOptions)
            .catch((e: Error) => {
                if (e.name !== 'AbortError') setLoadError(e.message)
            })

        return () => controller.abort()
    }, [])

    const isLondon = cities.includes(LONDON)
    const selection = { cities, neighbourhoods }
    const locationCount = countLocations(selection)
    const maxLocations = options?.maxLocationsPerSearch ?? Infinity
    const problem =
        cities.length === 0 ? 'Choose at least one city.'
        : isLondon && neighbourhoods.length === 0 ? 'Choose at least one London neighbourhood.'
        : locationCount > maxLocations ? `Choose at most ${maxLocations} locations.`
        : null

    function toggleCity(city: string) {
        setCities((current) => toggle(current, city))
    }

    function handleSubmit(e: SubmitEvent<HTMLFormElement>) {
        e.preventDefault()
        if (problem) return

        // Keep the chosen order of the options list, so the same search always gives the same URL
        const orderedCities = options!.cities.map((o) => o.value).filter((c) => cities.includes(c))

        // The search lives in the URL so results can be refreshed, bookmarked and shared
        navigate(`/results?${toSearchParams({ cities: orderedCities, neighbourhoods })}`)
    }

    if (loadError) {
        return <p role="alert" className="error">Couldn't load search options: {loadError}</p>
    }

    if (!options) {
        return <p className="muted" role="status">Loading locations…</p>
    }

    return (
        <form className={[styles.form, className].filter(Boolean).join(' ')} onSubmit={handleSubmit}>
            <fieldset className={styles.fieldset}>
                <legend className={styles.legend}>
                    Cities
                    <span className={styles.actions}>
                        <button type="button" className={styles.linkButton}
                            onClick={() => setCities(options.cities.map((o) => o.value))}>
                            Select all
                        </button>
                        <button type="button" className={styles.linkButton} onClick={() => setCities([])}
                            disabled={cities.length === 0}>
                            Clear
                        </button>
                    </span>
                </legend>
                <div className={styles.chips}>
                    {options.cities.map((o) => (
                        <label key={o.value} className={styles.chip}>
                            <input
                                type="checkbox"
                                checked={cities.includes(o.value)}
                                onChange={() => toggleCity(o.value)}
                            />
                            {o.label}
                        </label>
                    ))}
                </div>
            </fieldset>

            {isLondon && (
                <NeighbourhoodPicker
                    options={options.londonNeighbourhoods}
                    selected={neighbourhoods}
                    onChange={setNeighbourhoods}
                />
            )}

            <div className={styles.footer}>
                <span className={problem ? styles.problem : 'muted'} aria-live="polite">
                    {problem ?? `${locationCount} of up to ${maxLocations} locations`}
                </span>
                <button type="submit" className={styles.submit} disabled={problem !== null}>Search</button>
            </div>
        </form>
    )
}

interface NeighbourhoodPickerProps {
    options: SearchOptions['londonNeighbourhoods']
    selected: string[]
    onChange: (selected: string[]) => void
}

/** London has ~250 neighbourhoods, so they're filtered by typing rather than shown as one long list of chips. */
function NeighbourhoodPicker({ options, selected, onChange }: NeighbourhoodPickerProps) {
    const [filter, setFilter] = useState('')

    const labels = useMemo(() => new Map(options.map((o) => [o.value, o.label])), [options])

    const matches = useMemo(() => {
        const term = filter.trim().toLowerCase()
        return term ? options.filter((o) => o.label.toLowerCase().includes(term)) : options
    }, [options, filter])

    return (
        <fieldset className={styles.fieldset}>
            <legend className={styles.legend}>
                London neighbourhoods
                <span className={styles.actions}>
                    <button type="button" className={styles.linkButton} onClick={() => onChange([])}
                        disabled={selected.length === 0}>
                        Clear
                    </button>
                </span>
            </legend>

            {selected.length > 0 && (
                <ul className={styles.selected} aria-label="Chosen neighbourhoods">
                    {selected.map((value) => (
                        <li key={value} className={styles.tag}>
                            {labels.get(value) ?? value}
                            <button
                                type="button"
                                className={styles.remove}
                                onClick={() => onChange(selected.filter((s) => s !== value))}
                                aria-label={`Remove ${labels.get(value) ?? value}`}
                            >
                                ×
                            </button>
                        </li>
                    ))}
                </ul>
            )}

            <input
                type="search"
                className={styles.input}
                placeholder="Filter neighbourhoods, e.g. Camden"
                value={filter}
                onChange={(e) => setFilter(e.target.value)}
                aria-label="Filter neighbourhoods"
            />

            <div className={styles.list} role="group" aria-label="London neighbourhoods">
                {matches.length === 0 && <p className="muted">No neighbourhoods match “{filter}”.</p>}
                {matches.map((o) => (
                    <label key={o.value} className={styles.option}>
                        <input
                            type="checkbox"
                            checked={selected.includes(o.value)}
                            onChange={() => onChange(toggle(selected, o.value))}
                        />
                        {o.label}
                    </label>
                ))}
            </div>
        </fieldset>
    )
}

function toggle(values: string[], value: string): string[] {
    return values.includes(value) ? values.filter((v) => v !== value) : [...values, value]
}
