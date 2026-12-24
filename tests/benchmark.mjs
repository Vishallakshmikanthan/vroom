import { chromium } from 'playwright-core'
import { preview } from 'vite'

const server = await preview({ preview: { host: '127.0.0.1', port: 4183 } })
const browser = await chromium.launch({
  channel: process.env.BROWSER || 'chrome',
  args: ['--enable-unsafe-swiftshader'],
})
try {
  for (const [width, height, hasTouch] of [
    [1280, 720, false],
    [844, 390, true],
  ]) {
    const page = await browser.newPage({
      viewport: { width, height },
      hasTouch,
    })
    await page.addInitScript(() => {
      const original = WebGL2RenderingContext.prototype.drawElements
      WebGL2RenderingContext.prototype.drawElements = function (...args) {
        window.firstDraw ??= performance.now()
        return original.apply(this, args)
      }
    })
    await page.goto(server.resolvedUrls.local[0])
    await page.waitForFunction(() => !!window.firstDraw)
    await page.waitForTimeout(1000)
    // Cross multiple tile boundaries and keep the route repeatable.
    await page.click('#cruise')
    const report = await page.evaluate(async () => {
      const canvas = document.querySelector('#scene'),
        gl = canvas.getContext('webgl2')
      const ext = gl.getExtension('WEBGL_debug_renderer_info')
      const gpu = ext ? gl.getParameter(ext.UNMASKED_RENDERER_WEBGL) : 'unknown'
      const samples = []
      const frame = () =>
        new Promise((resolve) => requestAnimationFrame(resolve))
      let last = await frame(),
        start = last
      while (last - start < 15000) {
        const now = await frame()
        samples.push(now - last)
        last = now
      }
      samples.sort((a, b) => a - b)
      return {
        gpu,
        firstDrawMs: Math.round(window.firstDraw),
        frames: samples.length,
        fps: +((1000 * samples.length) / (last - start)).toFixed(1),
        p95FrameMs: Math.round(samples[Math.floor(samples.length * 0.95)]),
        worstMs: Math.round(samples.at(-1)),
        distance: document.querySelector('#journey').textContent,
        buffer: [canvas.width, canvas.height],
        heapMB: Math.round(performance.memory?.usedJSHeapSize / 1048576),
      }
    })
    console.log({ width, height, hasTouch, ...report })
    await page.close()
  }
} finally {
  await browser.close()
  await server.close()
}
