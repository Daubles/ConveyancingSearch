import styles from './StarRating.module.css'

interface StarRatingProps {
    rating: number | null
}

/** The API sends ratings in half-star units (0–10), so divide by 2 for a 0–5 star score. */
export function StarRating({ rating }: StarRatingProps) {
    if (rating == null) return <span className="muted">No rating</span>

    const stars = rating / 2
    return (
        <span className={styles.rating} aria-label={`${stars} out of 5 stars`}>
            <span className={styles.stars} aria-hidden="true">
                <span className={styles.filled} style={{ width: `${(stars / 5) * 100}%` }}>★★★★★</span>
                ★★★★★
            </span>
            <span className={styles.value}>{stars.toFixed(1)}</span>
        </span>
    )
}
