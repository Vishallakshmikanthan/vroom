import { hash } from './network.js'
export const weatherTypes = ['Clear', 'Overcast', 'Rain', 'Mist', 'Storm']
export function climate(saved) {
  const c = saved?.climate
  return {
    hour: Number.isFinite(c?.hour) ? c.hour % 24 : 6.72,
    elapsed: Number.isFinite(c?.elapsed) ? c.elapsed : 0,
    preset: weatherTypes.includes(c?.preset) ? c.preset : 'Dynamic',
    rate: [0, 1, 4].includes(c?.rate) ? c.rate : 1,
    rain: 0,
    mist: 0,
    cloud: 0,
    wet: 0,
    flash: 0,
  }
}
export function forecast(c, dt) {
  c.elapsed += dt
  c.hour = (c.hour + (c.rate * dt) / 30) % 24
  const cycle = Math.floor(c.elapsed / 72)
  c.name =
    c.preset === 'Dynamic'
      ? weatherTypes[(cycle + Math.floor(hash(cycle, 0) * 4)) % 5]
      : c.preset
  const storm = c.name === 'Storm',
    rain = storm ? 1 : c.name === 'Rain' ? 0.68 : 0
  const blend = 1 - Math.exp(-dt * (c.preset === 'Dynamic' ? 0.13 : 1.9))
  c.rain += (rain - c.rain) * blend
  c.cloud +=
    ((c.name === 'Clear' ? 0 : c.name === 'Mist' ? 0.6 : 1) - c.cloud) * blend
  c.mist += ((c.name === 'Mist' ? 1 : rain * 0.45) - c.mist) * blend
  c.wet +=
    (c.rain - c.wet) * (1 - Math.exp(-dt * (c.rain > c.wet ? 0.32 : 0.044)))
  c.flash =
    storm && c.rain > 0.45 ? Math.exp(-12 * ((c.elapsed + 2.3) % 10.61)) : 0
}
