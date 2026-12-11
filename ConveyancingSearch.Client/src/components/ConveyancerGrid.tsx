import { useMemo, useState } from 'react'
import type { ConveyancerSummary } from '../types/conveyancerSummary.ts'
import styles from './ConveyancerGrid.module.css'
import { StarRating } from './StarRating.tsx'

type SortKey = 'name' | 'location' | 'rating' | 'reviewCount'
type SortDirection = 'asc' | 'desc'

interface ConveyancerGridProps {
    conveyancers: ConveyancerSummary[]
}

export function ConveyancerGrid({ conveyancers }: ConveyancerGridProps) {
    // Default to best-rated first
    const [sortKey, setSortKey] = useState<SortKey>('rating')
    const [direction, setDirection] = useState<SortDirection>('desc')

    const sorted = useMemo(
        () => [...conveyancers].sort((a, b) => compare(a, b, sortKey, direction)),
        [conveyancers, sortKey, direction],
    )

    function sortBy(key: SortKey) {
        if (key === sortKey) {
            setDirection((d) => (d === 'asc' ? 'desc' : 'asc'))
        } else {
            setSortKey(key)
            setDirection(key === 'name' || key === 'location' ? 'asc' : 'desc')
        }
    }

    function header(key: SortKey, label: string) {
        const active = key === sortKey
        return (
            <th aria-sort={active ? (direction === 'asc' ? 'ascending' : 'descending') : 'none'}>
                <button type="button" className={styles.sortButton} onClick={() => sortBy(key)}>
                    {label}
                    <span aria-hidden="true" className={styles.sortIndicator}>
                        {active ? (direction === 'asc' ? '▲' : '▼') : '↕'}
                    </span>
                </button>
            </th>
        )
    }

    return (
        <div className={styles.scroll}>
            <table className={styles.grid}>
                <thead>
                    <tr>
                        {header('name', 'Name')}
                        {header('location', 'Location')}
                        <th>Address</th>
                        <th>Phone</th>
                        {header('rating', 'Rating')}
                        {header('reviewCount', 'Reviews')}
                    </tr>
                </thead>
                <tbody>
                    {sorted.map((c, i) => (
                        // Names aren't unique across branches or locations, so include the index.
                        <tr key={`${c.location}-${c.name}-${i}`}>
                            <td className={styles.name}>
                                {c.name}
                                {c.isNew && (
                                    <span className={styles.newTag} title="Not seen in earlier weeks">New</span>
                                )}
                            </td>
                            <td className={styles.nowrap}>{c.location}</td>
                            <td>{c.address ?? '—'}</td>
                            <td className={styles.nowrap}>
                                {c.phoneNumber ? <a href={`tel:${c.phoneNumber}`}>{c.phoneNumber}</a> : '—'}
                            </td>
                            <td className={styles.nowrap}><StarRating rating={c.rating} /></td>
                            <td className={styles.numeric}>{c.reviewCount?.toLocaleString() ?? '—'}</td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </div>
    )
}

// Missing values always sort last, whichever direction is chosen.
function compare(a: ConveyancerSummary, b: ConveyancerSummary, key: SortKey, direction: SortDirection) {
    const x = a[key]
    const y = b[key]

    if (x == null && y == null) return 0
    if (x == null) return 1
    if (y == null) return -1

    const result = typeof x === 'string'
        ? x.localeCompare(y as string, undefined, { sensitivity: 'base' })
        : x - (y as number)

    return direction === 'asc' ? result : -result
}
