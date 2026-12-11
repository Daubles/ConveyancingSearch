import type { ConveyancerSummary } from '../types/conveyancerSummary.ts'

const COLUMNS: { header: string; value: (c: ConveyancerSummary) => string | number | null }[] = [
    { header: 'Name', value: (c) => c.name },
    { header: 'Location', value: (c) => c.location },
    { header: 'Address', value: (c) => c.address },
    { header: 'Phone', value: (c) => c.phoneNumber },
    // Ratings arrive in half-star units
    { header: 'Rating (stars)', value: (c) => (c.rating == null ? null : c.rating / 2) },
    { header: 'Reviews', value: (c) => c.reviewCount },
    { header: 'New this week', value: (c) => (c.isNew ? 'Yes' : 'No') },
]

/** The listings as CSV, one row per listing, ready for Excel or a CRM import. */
export function toCsv(conveyancers: ConveyancerSummary[]): string {
    const rows = [
        COLUMNS.map((c) => c.header),
        ...conveyancers.map((conveyancer) => COLUMNS.map((c) => c.value(conveyancer))),
    ]
    return rows.map((row) => row.map(escapeCell).join(',')).join('\r\n')
}

export function downloadCsv(conveyancers: ConveyancerSummary[], fileName: string) {
    // The byte-order mark makes Excel read the file as UTF-8, so names with accents survive.
    const blob = new Blob(['﻿', toCsv(conveyancers)], { type: 'text/csv;charset=utf-8' })
    const url = URL.createObjectURL(blob)

    const link = document.createElement('a')
    link.href = url
    link.download = fileName
    link.click()

    URL.revokeObjectURL(url)
}

function escapeCell(value: string | number | null): string {
    if (value == null) return ''
    if (typeof value === 'number') return String(value)

    // Scraped text could start with a formula character, which spreadsheets would run; a leading quote stops that.
    const safe = /^[=+\-@\t\r]/.test(value) ? `'${value}` : value
    return /[",\r\n]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe
}
