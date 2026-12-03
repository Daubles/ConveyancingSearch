import { SearchForm } from '../components/SearchForm.tsx'
import styles from './HomePage.module.css'

export function HomePage() {
    return (
        <section className={styles.page}>
            <h1>Find a conveyancer</h1>
            <p className={styles.lede}>Compare conveyancing solicitors near you by rating and reviews.</p>
            <div className={styles.card}>
                <SearchForm />
            </div>
        </section>
    )
}
