// Fetches JSON from the API, turning ASP.NET ProblemDetails responses into readable errors.
export async function getJson<T>(url: string, signal?: AbortSignal): Promise<T> {
    const response = await fetch(url, { signal })

    if (!response.ok) {
        const problem = await response.json().catch(() => null)
        throw new Error(problem?.detail ?? problem?.title ?? `Request failed (${response.status})`)
    }

    return await response.json() as Promise<T>
}
