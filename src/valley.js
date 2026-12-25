import {
  north,
  spacing,
  roads,
  highway,
  cityAt,
  hash,
  lakeAt,
} from './network.js'
export { north, east, spacing, roads, onRoad } from './network.js'
export const tileSize = 128
const { sin, cos, abs } = Math
function rolling(x, z) {
  const { primary: d, v, row } = highway(x, z)
  const hills =
    7 * sin(x / 147) +
    10 * sin(z / 165) +
    4 * sin((x + z) / 104) +
    3 * cos((z - x) / 76)
  const t = Math.min(1, Math.max(0, (d - 10) / 125))
  const ground =
    hills +
    t *
      t *
      (3 - 2 * t) *
      ((12 + 9 * sin(x / 721 + z / 654)) * sin(x / 49) * cos(z / 64) +
        18 * cos((x - z) / 136) +
        7 * sin((x + z) / 33))
  // Lift the causeway deck above the banks and ease it into both approaches.
  if (row !== 0 || x < 590 || x > 900 || abs(v) > 110) return ground
  const ease = (t) => t * t * (3 - 2 * t)
  const blend =
    ease(Math.min(1, (x - 590) / 90, (900 - x) / 95)) *
    ease(Math.min(1, (47 - abs(v)) / 35))
  const deck = -4.8 + 0.012 * (x - 719)
  const bank =
    ease(Math.min(1, (x - 590) / 88, (900 - x) / 90)) *
    ease(Math.min(1, (110 - abs(v)) / 45))
  const plain =
    ground +
    (deck - 2 + 0.36 * sin(x * 0.32 + v * 0.41) + 0.26 * cos(v) - ground) * bank
  return plain + (deck - plain) * blend
}
// The stunt yard blends into the valley and shares its exact profile with physics.
export function yard(x, z) {
  return Math.abs(x - 432) < 40 && Math.abs(z - 247) < 123
}
function terrain(x, z) {
  const outside = rolling(x, z)
  if (!yard(x, z)) return outside
  const edge = Math.min(
    1,
    (40 - Math.abs(x - 432)) / 13,
    (123 - Math.abs(z - 247)) / 17,
  )
  const ramp = (cx, cz, amp) =>
    amp *
    Math.max(0, 1 - Math.abs(x - cx) / 11) ** 0.36 *
    Math.exp(-(((z - cz) / 9) ** 2))
  const park =
    4 + ramp(432, 244, 2.9) + ramp(410, 178, 3.3) + ramp(454, 296, 3.4)
  return outside + (park - outside) * edge * edge * (3 - 2 * edge)
}
const stations = new Map()
export function waterLevel(lake) {
  return (lake.level ??= terrain(lake.x, lake.z) - 3)
}
export function height(x, z) {
  const ground = terrain(x, z),
    l = lakeAt(x, z)
  if (!l) return ground
  const radius =
    Math.hypot((x - l.x) / l.rx, (z - l.z) / l.rz) +
    0.037 * sin(x / 9 + z / 11) +
    0.043 * cos(x / 13 - z / 7)
  if (radius > 1.53) return ground
  const d = roads(x, z).d
  const f = Math.min(
    1,
    Math.max(0, (1.53 - radius) / 0.44),
    Math.max(0, (d - 8) / 20),
  )
  const bed = waterLevel(l) + Math.max(-5, (radius - 1) * 14)
  return ground + (bed - ground) * f * f * (3 - 2 * f)
}
export function depth(x, z) {
  const l = lakeAt(x, z)
  if (
    !l ||
    Math.hypot((x - l.x) / l.rx, (z - l.z) / l.rz) > 1.1 ||
    roads(x, z).d <= 8
  )
    return 0
  return Math.max(0, waterLevel(l) - height(x, z))
}
export function station(i, j) {
  const key = i + ',' + j
  if (!stations.has(key)) {
    if (stations.size > 320) stations.delete(stations.keys().next().value)
    for (let n = 0; n < 20; n++) {
      const z = j * spacing - 72 + n * 26,
        x = north(z, i) + 21
      if (roads(x, z).d >= 15 && !depth(x, z)) {
        stations.set(key, { x, z })
        break
      }
    }
  }
  return stations.get(key)
}
export function nearestStation(x, z) {
  let best = null
  const i = Math.round(x / spacing),
    j = Math.round(z / spacing)
  for (let a = i - 1; a <= i + 1; a++)
    for (let b = j - 1; b <= j + 1; b++) {
      const p = station(a, b)
      const distance = Math.hypot(p.x - x, p.z - z)
      if (!best || best.distance > distance) best = { ...p, distance }
    }
  return best
}
export function urban(x, z) {
  const { col, row, u, v } = highway(x, z)
  return cityAt(col, row) && Math.max(abs(u), abs(v)) < 176
}
export function district(x, z) {
  const { col: i, row: j } = highway(x, z)
  const names = [
    'Cedar',
    'Silver',
    'Willow',
    'Fox',
    'Pine',
    'Amber',
    'Birch',
    'Eagle',
  ]
  const places = [
    'Vale',
    'Ridge',
    'Hollow',
    'Heights',
    'Creek',
    'Pines',
    'Glen',
    'Meadows',
  ]
  if (urban(x, z)) return names[Math.floor(hash(i, j) * 8)] + ' City'
  return (
    names[Math.floor(hash(i, j) * 8)] + ' ' + places[Math.floor(hash(j, i) * 8)]
  )
}
function randomAt(i, j) {
  let n = Math.imul(i, 73856093) ^ Math.imul(j, 19349663) ^ 0x75d515
  return () => {
    n ^= n << 13
    n ^= n >>> 17
    n ^= n << 5
    return (n >>> 0) / 4294967296
  }
}
export function features(i, j) {
  const rand = randomAt(i, j),
    items = []
  const ox = i * tileSize,
    oz = j * tileSize
  function add(kind, x, z, r, size, shade = rand()) {
    const y = height(x, z)
    items.push({ kind, x, z, y, r, size, shade })
  }
  // Stations have a forecourt beside the north-south road. Keep every
  // neighbouring tile clear of the entrance, even across a chunk boundary.
  const depot = nearestStation(ox + 64, oz + 64)
  if (
    depot.x >= ox &&
    depot.x < ox + 128 &&
    depot.z >= oz &&
    depot.z < oz + 128
  )
    add('station', depot.x, depot.z, 6.8, 1)
  for (let a = 0; a < 8; a++)
    for (let b = 0; b < 8; b++) {
      const x = ox + 16 * a + 5 + 6 * rand(),
        z = oz + 16 * b + 5 + 6 * rand()
      const { u, v, d, col, row } = roads(x, z)
      const distance = Math.hypot(x - depot.x, z - depot.z)
      if (
        yard(x, z) ||
        depth(x, z) > 0.01 ||
        d < 14 ||
        distance < 25 ||
        Math.hypot(x, z) < 19
      )
        continue
      // Leave the approach open so the skyline reads across the viaduct.
      if (row === 0 && x > 643 && x < 837 && abs(v) < 118) continue
      const inTown =
        Math.max(abs(u), abs(v)) <
        (cityAt(col, row) ? 182 : 80 + hash(col, row, 3) * 57)
      if (inTown && urban(x, z) && rand() < 0.68) {
        const floors = Math.round(
          (14 + rand() * 31) *
            (x > 830 && x < 882 && z > -220 && z < 20 ? 0.25 : 0.47),
        )
        add('tower', x, z, 7, floors * 3)
        continue
      }
      if ((inTown && d < 55 && rand() < 0.65) || (d < 26 && rand() < 0.12)) {
        add('house', x, z, 7, 0.83 + rand() * 0.34)
        continue
      }
      const canopy =
        0.34 +
        0.21 * sin(x / 240 - z / 533) +
        0.27 * sin(x / 52 + z / 49) +
        0.2 * cos(z / 31 - x / 75)
      if (rand() < canopy) {
        add('pine', x, z, 0.53, 5 + rand() * 12)
        if (!inTown && d > 22 && rand() < 0.6 && !depth(x + 5, z - 4))
          add('pine', x + 5, z - 4, 0.41, 4 + rand() * 8)
      } else if (d > 14 && rand() < 0.1)
        add('stone', x, z, 1.65, 1 + rand() * 1.8)
    }
  return items
}
export function featureCache() {
  const tiles = new Map()
  return (i, j) => {
    const key = i + ',' + j
    if (!tiles.has(key)) {
      if (tiles.size >= 144) tiles.delete(tiles.keys().next().value)
      tiles.set(key, features(i, j))
    }
    return tiles.get(key)
  }
}
export function nearby(x, z, query, extent, accept) {
  for (
    let i = Math.floor((x - extent) / tileSize);
    i <= Math.floor((x + extent) / tileSize);
    i++
  )
    for (
      let j = Math.floor((z - extent) / tileSize);
      j <= Math.floor((z + extent) / tileSize);
      j++
    )
      for (const item of query(i, j)) {
        if (abs(x - item.x) < extent && abs(z - item.z) < extent) accept(item)
      }
}
