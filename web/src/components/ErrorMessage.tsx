import { ApiError } from '../api/client'

// Shows the API's message for a failed request or form
export function ErrorMessage({ error }: { error: unknown }) {
  if (!error) return null
  const message = error instanceof Error ? error.message : 'Something went wrong.'
  const notFound = error instanceof ApiError && error.status === 404

  return (
    <p role="alert" className="error">
      {notFound ? "That doesn't exist." : message}
    </p>
  )
}
