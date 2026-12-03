// Builds the toolbar into one minified, dependency-free script and reports its compressed size.
// Fails when the gzip size reaches the budget.

import { build } from 'esbuild'
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { brotliCompressSync, gzipSync } from 'node:zlib'

const BUDGET = 30 * 1024
const root = resolve(import.meta.dirname, '..')
const out = join(root, 'dist', 'eqlio-toolbar.js')
const { version } = JSON.parse(readFileSync(join(root, 'package.json'), 'utf8'))

mkdirSync(join(root, 'dist'), { recursive: true })
await build({
  entryPoints: [join(root, 'src', 'index.ts')],
  outfile: out,
  bundle: true,
  format: 'iife',
  target: ['es2020', 'chrome100', 'firefox100', 'safari16'],
  minify: true,
  legalComments: 'none',
  banner: { js: `/*! Eqlio visitor toolbar ${version} | AGPL-3.0 */` },
  logLevel: 'warning',
})

const code = readFileSync(out)
const sizes = {
  file: 'dist/eqlio-toolbar.js',
  bytes: code.length,
  gzip: gzipSync(code, { level: 9 }).length,
  brotli: brotliCompressSync(code).length,
  budget: BUDGET,
}
writeFileSync(join(root, 'dist', 'size.json'), JSON.stringify(sizes, null, 2) + '\n')
const kb = (n) => `${(n / 1024).toFixed(1)} KB`
console.log(`${sizes.file}: ${kb(sizes.bytes)}, gzip ${kb(sizes.gzip)}, brotli ${kb(sizes.brotli)} (budget ${kb(BUDGET)} gzip)`)
if (sizes.gzip >= BUDGET) {
  console.error('The toolbar is over its size budget.')
  process.exit(1)
}
