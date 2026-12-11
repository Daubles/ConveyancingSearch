import { Link, Route, Routes } from 'react-router'
import { HomePage } from './pages/HomePage.tsx'
import { SearchResultsPage } from './pages/SearchResultsPage.tsx'
import styles from './App.module.css'

function App() {
    return (
        <>
            <header className={styles.header}>
                <Link to="/" className={styles.brand}>Conveyancing Search</Link>
            </header>

            <main className={styles.main}>
                <Routes>
                    <Route path="/" element={<HomePage />} />
                    <Route path="/results" element={<SearchResultsPage />} />
                    <Route path="*" element={<p>Page not found. <Link to="/">Go home</Link>.</p>} />
                </Routes>
            </main>
        </>
    )
}

export default App
