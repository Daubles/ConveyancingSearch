interface ProblemDetails {
    title?: string
    detail?: string
    /** Present on validation problems: messages keyed by the field they're about. */
    errors?: Record<string, string[]>
}

// Fetches JSON from the API, turning ASP.NET ProblemDetails responses into readable errors.
export async function getJson<T>(url: string, signal?: AbortSignal): Promise<T> {
    const response = await fetch(url, { signal })

    if (!response.ok) {
        const problem: ProblemDetails | null = await response.json().catch(() => null)
        throw new Error(describe(problem) ?? `Request failed (${response.status})`)
    }

    return await response.json() as Promise<T>
}

// Validation messages say what to fix, so prefer them over the generic title.
function describe(problem: ProblemDetails | null): string | undefined {
    const validationMessages = Object.values(problem?.errors ?? {}).flat()
    if (validationMessages.length > 0) return validationMessages.join(' ')

    return problem?.detail ?? problem?.title
}
