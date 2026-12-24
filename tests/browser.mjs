import assert from 'node:assert/strict'
import { chromium } from 'playwright-core'
import { fleet } from '../src/fleet.js'
import { preview } from 'vite'
import { advance, freshRace, road } from '../src/race.js'

const server = await preview({ preview: { host: '127.0.0.1', port: 4182 } })
const browser = await chromium.launch({
  channel: process.env.BROWSER || 'chrome',
  args: ['--enable-unsafe-swiftshader'],
})
try {
  const page = await browser.newPage({
    viewport: { width: 640, height: 360 },
    hasTouch: true,
  })
  const errors = []
  page.on('pageerror', (e) => errors.push(String(e)))
  page.on('console', (e) => {
    if (e.type() === 'error') errors.push(e.text())
  })
  page.on('response', (res) => {
    if (res.status() >= 400) errors.push(res.url())
  })
  // Drive real animation frames with an explicit clock, leaving game logic intact.
  await page.addInitScript(() => {
    let frames = [],
      time
    window.requestAnimationFrame = (fn) => frames.push(fn)
    window.step = (ms) => {
      time = (time ?? performance.now()) + ms
      const pending = frames
      frames = []
      pending.forEach((fn) => fn(time))
    }
  })
  await page.goto(server.resolvedUrls.local[0])
  const step = (ms) => page.evaluate((ms) => window.step(ms), ms)
  const read = (id) => page.locator('#' + id).textContent()
  const click = (id) => page.locator('#' + id).evaluate((b) => b.click())
  await step(0)
  assert.equal(await page.locator('.clock').isVisible(), false)
  await click('cruise')
  for (let i = 0; i < 35; i++) await step(1000)
  assert.deepEqual(errors, [])
  assert.ok(parseFloat(await read('journey')) > 0.5)
  assert.equal(
    await page.locator('#cruise').getAttribute('aria-pressed'),
    'true',
  )
  await page.keyboard.down('a')
  await step(1800)
  await page.keyboard.up('a')
  await click('services')
  assert.equal(await page.locator('#dispatch').isVisible(), true)
  const request = (key) =>
    page
      .locator('[data-service="' + key + '"]')
      .evaluate((button) => button.click())
  await request('tow')
  await step(16)
  assert.equal(await read('speed'), '000')
  for (let i = 0; i < 3; i++) await step(2000)
  await page.keyboard.press('t')
  await step(20)
  for (const key of ['repair', 'fuel', 'route', 'garage']) {
    await click('services')
    await request(key)
    await step(20)
    if (key === 'garage') await page.keyboard.press('t')
  }
  await click('services')
  const origin = await read('district')
  await page.selectOption('#mapScale', '1800')
  await page.locator('#atlas').evaluate((canvas) => {
    const bounds = canvas.getBoundingClientRect()
    canvas.dispatchEvent(
      new MouseEvent('click', {
        clientX: bounds.left + bounds.width * 0.8,
        clientY: bounds.top + bounds.height * 0.51,
      }),
    )
  })
  assert.ok(await page.locator('#fastTravel').isVisible())
  await request('travel')
  await step(20)
  assert.notEqual(await read('district'), origin)
  await page.reload()
  await step(20)
  assert.notEqual(await read('district'), origin)
  assert.ok(parseFloat(await read('journey')) > 0.5)
  assert.equal(await read('health'), 'Damage 0%')
  assert.equal(await read('tank'), 'Fuel 100%')
  console.log(
    'PASS simulation, streamed terrain, cruise, services and saved position',
  )
  const openFleet = async () => {
    await click('fleet')
    assert.ok(await page.locator('#garage').isVisible())
  }
  for (const model of Object.values(fleet)) {
    await openFleet()
    await page
      .getByRole('button', { name: model.category, exact: true })
      .evaluate((b) => b.click())
    await page
      .locator('[data-id="' + model.id + '"]')
      .evaluate((b) => b.click())
    await click('take')
    await step(60)
    assert.deepEqual(errors, [])
    assert.match(await read('notice'), /ready/)
  }
  console.log('PASS garage, all 44 rendered models and five categories')
  for (const id of ['city', 'taxi', 'courier', 'lake', 'air', 'stunts']) {
    await openFleet()
    await page.selectOption('#job', id)
    await click('startJob')
    await step(25)
    assert.deepEqual(errors, [])
  }
  await page.keyboard.down('w')
  for (let i = 0; i < 14; i++) await step(500)
  await page.keyboard.up('w')
  await page.waitForTimeout(110)
  await step(30)
  assert.match(await read('notice'), /jump/)
  await click('services')
  await page.selectOption('#hour', '23')
  await page.selectOption('#weather', 'Storm')
  await page.selectOption('#clockRate', '0')
  await click('closeMap')
  await page.waitForTimeout(110)
  await step(1500)
  assert.match(await read('conditions'), /23:00.*Storm/)
  await click('pause')
  await step(20)
  await click('restart')
  await step(40)
  await page.keyboard.press('f')
  await step(30)
  assert.match(await read('notice'), /On foot/)
  await page.keyboard.press('f')
  await step(30)
  console.log('PASS missions, jump, night storm and walking')
  const combatStep = async (ms) => {
    await page.waitForTimeout(102)
    await step(ms)
    assert.deepEqual(errors, [])
  }
  await page.keyboard.down('j')
  await combatStep(250)
  assert.equal(await read('stars'), '★☆☆☆☆')
  for (let i = 0; i < 11; i++) await combatStep(1000)
  await page.keyboard.up('j')
  assert.equal(await read('stars'), '★★★★★')
  const emp = await page.locator('[data-key=pulse]').boundingBox()
  await page.touchscreen.tap(emp.x + 8, emp.y + 8)
  await page.keyboard.down('b')
  await combatStep(250)
  await page.keyboard.up('b')
  assert.match(await read('emp'), /\ds/)
  await page.keyboard.press('t')
  await combatStep(20)
  assert.ok(await page.locator('#wanted').isHidden())
  assert.match(await read('notice'), /Busted/)
  console.log(
    'PASS combat, police reinforcements, touch EMP, rear view and surrender',
  )
  await click('event')
  await step(20)
  assert.equal(await page.locator('.clock').isVisible(), true)
  assert.equal(await read('time'), '00:45')
  await page.keyboard.down('ArrowUp')
  await step(3000)
  assert.equal(await read('count'), '1')
  assert.equal(await read('time'), '00:52')
  await page.keyboard.up('ArrowUp')
  await page.keyboard.press('Escape')
  await step(20000)
  assert.equal(await read('title'), 'Paused')
  assert.equal(await read('time'), '00:52')
  await click('resume')
  await step(54000)
  assert.equal(await read('title'), 'Game Over')
  await click('restart')
  await step(1)
  assert.equal(await read('speed'), '000')
  console.log('PASS checkpoint, pause, timeout, restart')

  await page.setViewportSize({ width: 390, height: 844 })
  await step(1)
  await page.waitForFunction(
    () => !document.querySelector('#rotate').hidden,
    {},
    { polling: 50 },
  )
  await click('portrait')
  const session = await page.context().newCDPSession(page)
  const touch = async (type, ...buttons) => {
    const touchPoints = await Promise.all(
      buttons.map(async (key, id) => {
        const { x, y, width, height } = await page
          .locator('[data-key=' + key + ']')
          .boundingBox()
        return { x: x + width / 2, y: y + height / 2, id }
      }),
    )
    await session.send('Input.dispatchTouchEvent', { type, touchPoints })
  }
  await touch('touchStart', 'gas', 'left')
  await step(1500)
  assert.ok(Number(await read('speed')) > 0)
  await touch('touchEnd')
  await touch('touchStart', 'brake')
  await step(1500)
  assert.equal(await read('speed'), '000')
  await touch('touchEnd')
  console.log('PASS portrait multi-touch throttle and braking')
  await page.setViewportSize({ width: 844, height: 390 })
  await step(10)
  await touch('touchStart', 'gas', 'right')
  await step(1000)
  assert.ok(Number(await read('speed')) > 0)
  await touch('touchEnd')
  await touch('touchStart', 'handbrake')
  await step(2200)
  assert.equal(await read('speed'), '000')
  await touch('touchEnd')
  await page.keyboard.press('r')
  await step(20)
  assert.equal(await read('speed'), '000')
  console.log('PASS landscape multi-touch and recovery')
  await click('pause')
  await step(10)
  await click('restart')
  await page.setViewportSize({ width: 640, height: 360 })
  await step(10)
  await page.keyboard.down('w')
  const prediction = freshRace()
  const dt = 0.65
  for (let i = 0; i < 170; i++) {
    const r = prediction
    const demand =
      road(r.s + dt * r.speed * 0.6).curve * r.speed * r.speed * 0.135 -
      r.offset * 1.4 -
      r.slip * 0.27
    const code = demand > 3 ? 'KeyD' : demand < -3 ? 'KeyA' : null
    await page.evaluate(
      ({ code, dt }) => {
        if (code) dispatchEvent(new KeyboardEvent('keydown', { code }))
        window.step(dt * 1000)
        if (code) dispatchEvent(new KeyboardEvent('keyup', { code }))
      },
      { code, dt },
    )
    advance(r, { gas: true, left: code === 'KeyA', right: code === 'KeyD' }, dt)
    if (r.state === 'finished') break
  }
  await page.keyboard.up('w')
  assert.equal(await read('count'), '6')
  assert.equal(await read('title'), 'Finished')
  assert.equal(prediction.state, 'finished')
  const shown = (Math.ceil(prediction.time * 100 - 1e-7) / 100)
    .toFixed(2)
    .padStart(5, '0')
  assert.equal(await read('result'), '00:' + shown + ' remaining')
  console.log('PASS full race', await read('result'))
  await click('restart')
  await step(1)
  assert.equal(await read('time'), '00:45')
  assert.equal(await read('count'), '0')
  await click('pause')
  await step(10)
  await page.evaluate(() => {
    for (const [id, v] of [
      ['handling', 'simcade'],
      ['transmission', 'manual'],
      ['view', 'Far'],
    ]) {
      const el = document.getElementById(id)
      el.value = v
      el.dispatchEvent(new Event('change', { bubbles: true }))
    }
  })
  await click('resume')
  await page.keyboard.down('w')
  await step(2400)
  assert.equal(await read('gear'), '1')
  await page.keyboard.press('e')
  await step(400)
  assert.equal(await read('gear'), '2')
  await page.keyboard.up('w')
  await page.evaluate(() => dispatchEvent(new Event('blur')))
  await step(20)
  assert.equal(await read('title'), 'Paused')
  if (await page.locator('#tilt').isVisible()) {
    await page.evaluate(async () => {
      // Explicitly simulate the permission response. A real prompt is a
      // hardware acceptance check and cannot be answered by this test.
      DeviceOrientationEvent.requestPermission = async () => 'granted'
      document.querySelector('#tilt').click()
      await Promise.resolve()
      dispatchEvent(
        new DeviceOrientationEvent('deviceorientation', { beta: 0, gamma: 0 }),
      )
    })
    assert.equal(await read('tilt'), 'Disable tilt')
    await click('tilt')
    assert.equal(await read('tilt'), 'Enable tilt')
    console.log('PASS simulated tilt calibration and release')
  }
  await page.addInitScript(() => {
    Object.defineProperty(navigator, 'getGamepads', {
      value() {
        throw new DOMException('Denied', 'SecurityError')
      },
    })
  })
  await page.reload()
  await step(20)
  assert.equal(await read('mode'), 'simcade  /  MT')
  assert.equal(await page.locator('#view').inputValue(), 'Far')
  await page.keyboard.down('w')
  await step(1000)
  assert.ok(Number(await read('speed')) > 0)
  console.log('PASS setup persistence, manual shifts and focus pause')
  assert.deepEqual(errors, [])
  console.log('PASS clean restart and no console or network errors')
} finally {
  await browser.close()
  await server.close()
}
