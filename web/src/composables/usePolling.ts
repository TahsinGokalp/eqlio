import { onBeforeUnmount, onMounted } from 'vue'

/**
 * Calls `tick` when the component mounts and again after the delay it returns,
 * until the component unmounts.
 */
export function usePolling(tick: () => Promise<number>) {
  let timer: number | undefined
  let stopped = false

  async function run() {
    window.clearTimeout(timer)
    const delay = await tick()
    if (!stopped) {
      timer = window.setTimeout(run, delay)
    }
  }

  onMounted(run)
  onBeforeUnmount(() => {
    stopped = true
    window.clearTimeout(timer)
  })

  return { refreshNow: run }
}
