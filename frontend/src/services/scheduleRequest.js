// Start external work after the effect setup completes. Cleanup cancels work
// that has not started (including React Strict Mode's discarded setup).
// In-flight requests retain their caller's existing cancellation/generation logic.
export function scheduleRequest(start) {
  const timer = setTimeout(start, 0);
  return () => clearTimeout(timer);
}
