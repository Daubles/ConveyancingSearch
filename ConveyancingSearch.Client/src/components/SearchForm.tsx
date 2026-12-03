import { useEffect, useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router'
import { getSearchOptions } from '../api/getSearchOptions.ts'
import { LONDON, type SearchOptions } from '../types/searchOptions.ts'
import styles from './SearchForm.module.css'

interface SearchFormProps {
    initialCity?: string
    initialNeighbourhood?: string
    compact?: boolean
    className?: string
}

export function SearchForm({ initialCity = '', initialNeighbourhood = '', compact = false, className }: SearchFormProps) {
    const navigate = useNavigate()
    const [options, setOptions] = useState<SearchOptions | null>(null)
    const [loadError, setLoadError] = useState<string | null>(null)
    const [city, setCity] = useState(initialCity)
    const [neighbourhood, setNeighbourhood] = useState(initialNeighbourhood)

    useEffect(() => {
        const controller = new AbortController()

        getSearchOptions(controller.signal)
            .then(setOptions)
            .catch((e: Error) => {
                if (e.name !== 'AbortError') setLoadError(e.message)
            })

        return () => controller.abort()
    }, [])

    const isLondon = city === LONDON

    function handleCityChange(value: string) {
        setCity(value)
        // A neighbourhood is only accepted for London, so clear it on any change
        setNeighbourhood('')
    }

    function handleSubmit(e: SubmitEvent<HTMLFormElement>) {
        e.preventDefault()

        const params = new URLSearchParams({ city })
        if (isLondon) params.set('neighbourhood', neighbourhood)

        // The search lives in the URL so results can be refreshed, bookmarked and shared
        navigate(`/results?${params}`)
    }

    if (loadError) {
        return <p role="alert" className="error">Couldn't load search options: {loadError}</p>
    }

    return (
        <form
            className={[styles.form, compact && styles.compact, className].filter(Boolean).join(' ')}
            onSubmit={handleSubmit}
        >
            <label className={styles.field}>
                <span>City</span>
                <select
                    className={styles.select}
                    value={city}
                    onChange={(e) => handleCityChange(e.target.value)}
                    disabled={!options}
                    required
                >
                    <option value="" disabled>
                        {options ? 'Choose a city' : 'Loading…'}
                    </option>
                    {options?.cities.map((o) => (
                        <option key={o.value} value={o.value}>{o.label}</option>
                    ))}
                </select>
            </label>

            {isLondon && (
                <label className={styles.field}>
                    <span>Neighbourhood</span>
                    <select
                        className={styles.select}
                        value={neighbourhood}
                        onChange={(e) => setNeighbourhood(e.target.value)}
                        required
                    >
                        <option value="" disabled>Choose a neighbourhood</option>
                        {options?.londonNeighbourhoods.map((o) => (
                            <option key={o.value} value={o.value}>{o.label}</option>
                        ))}
                    </select>
                </label>
            )}

            <button type="submit" className={styles.submit} disabled={!options}>Search</button>
        </form>
    )
}
