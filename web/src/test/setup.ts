import { afterEach } from 'vitest'

// jsdom has no matchMedia or ResizeObserver; the theme and the sidebar use them.
if (typeof window.matchMedia !== 'function') {
  window.matchMedia = (query: string) =>
    ({
      matches: false,
      media: query,
      onchange: null,
      addEventListener() {},
      removeEventListener() {},
      addListener() {},
      removeListener() {},
      dispatchEvent: () => false,
    }) as MediaQueryList
}

if (typeof window.ResizeObserver !== 'function') {
  window.ResizeObserver = class {
    observe() {}
    unobserve() {}
    disconnect() {}
  }
}

Element.prototype.scrollIntoView ??= function () {}

afterEach(() => {
  document.body.innerHTML = ''
  document.documentElement.classList.remove('dark')
  localStorage.clear()
})
