// A fake OpenAI-compatible provider for the end-to-end test. It answers explanations with fixed text and fixes by
// adding a text alternative to an image, so the worker's check of the fix passes. Streams when asked to.
//
// It also plays another site that adds the visitor toolbar: GET /visitor?lang=…&code=… answers a page holding the
// embed code. It is on the same private network as the installation, as browsers refuse to load a script from a
// private address into a public page.
import { createServer } from 'node:http'

const model = 'fake-model'
const explanation = 'This image has no text alternative, so screen reader users do not know what it shows.'

function answer(body) {
  const system = body.messages.find((m) => m.role === 'system')?.content ?? ''
  const user = body.messages.filter((m) => m.role === 'user').at(0)?.content ?? ''
  if (!system.includes('You fix web accessibility')) {
    return system ? explanation : 'ok'
  }
  const html = /html:\n([\s\S]*?)\n<\/untrusted_element>/.exec(user)?.[1]?.trim() ?? ''
  const fixed = html.replace(/<img(?![^>]*\balt=)/, '<img alt="Company logo"')
  return `<fixed_html>\n${fixed}\n</fixed_html>\n<reason>\nAdded a text alternative to the image.\n</reason>\n<needs_review>yes</needs_review>`
}

const server = createServer(async (request, response) => {
  const url = new URL(request.url, 'http://localhost')
  if (request.method === 'GET' && url.pathname === '/v1/models') {
    response.writeHead(200, { 'Content-Type': 'application/json' })
    response.end(JSON.stringify({ object: 'list', data: [{ id: model, object: 'model' }] }))
    return
  }
  if (request.method === 'GET' && url.pathname === '/visitor') {
    const lang = (url.searchParams.get('lang') ?? 'en').replace(/[^a-z]/g, '')
    response.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' })
    response.end(`<!doctype html><html lang="${lang}"><head><meta charset="utf-8"><title>Visitor site</title></head>` +
      `<body><main><h1>Visitor site</h1><p>Some text.</p></main>${url.searchParams.get('code') ?? ''}</body></html>`)
    return
  }
  if (request.method !== 'POST' || url.pathname !== '/v1/chat/completions') {
    response.writeHead(404).end()
    return
  }
  let raw = ''
  for await (const chunk of request) raw += chunk
  const body = JSON.parse(raw)
  const text = answer(body)
  const usage = { prompt_tokens: 100, completion_tokens: 20, total_tokens: 120 }
  if (!body.stream) {
    response.writeHead(200, { 'Content-Type': 'application/json' })
    response.end(JSON.stringify({
      id: 'fake', object: 'chat.completion', model,
      choices: [{ index: 0, message: { role: 'assistant', content: text }, finish_reason: 'stop' }],
      usage,
    }))
    return
  }
  response.writeHead(200, { 'Content-Type': 'text/event-stream' })
  const pieces = text.match(/[\s\S]{1,24}/g) ?? ['']
  for (const piece of pieces) {
    response.write(`data: ${JSON.stringify({ id: 'fake', object: 'chat.completion.chunk', model, choices: [{ index: 0, delta: { content: piece }, finish_reason: null }] })}\n\n`)
  }
  response.write(`data: ${JSON.stringify({ id: 'fake', object: 'chat.completion.chunk', model, choices: [{ index: 0, delta: {}, finish_reason: 'stop' }], usage })}\n\n`)
  response.end('data: [DONE]\n\n')
})

server.listen(8080, '0.0.0.0')
