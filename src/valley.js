// Pure world queries shared by simulation, streaming, recovery and navigation.
export const tileSize = 128,
  spacing = 512
export const wrap = (n) => n - Math.round(n / spacing) * spacing
const { sin, cos, abs } = Math
export const north = (z) =>
  38 * (1 - cos(z / 135)) + 18 * (1 - cos(z / 69)) + 48 * sin(-z / 315)
export const east = (x) => -172 + 42 * sin(x / 128) + 21 * sin(x / 67)
export function roads(x, z) {
  const u = wrap(x - north(z)),
    v = wrap(z - east(x))
  return { u, v, d: Math.min(abs(u), abs(v)) }
}
export function height(x, z) {
  const { d } = roads(x, z)
  const hills =
    7 * sin(x / 147) +
    10 * sin(z / 165) +
    4 * sin((x + z) / 104) +
    3 * cos((z - x) / 76)
  const t = Math.min(1, Math.max(0, (d - 10) / 125))
  return (
    hills +
    t *
      t *
      (3 - 2 * t) *
      (13 * sin(x / 49) * cos(z / 64) +
        18 * cos((x - z) / 136) +
        7 * sin((x + z) / 33))
  )
}
export function onRoad(x, z) {
  const { u, v } = roads(x, z)
  if (abs(u) <= abs(v)) {
    const heading = Math.atan((north(z - 1) - north(z + 1)) * 0.5)
    return { x: x - u, z, heading }
  }
  return {
    x,
    z: z - v,
    heading: Math.PI / 2 + Math.atan((east(x + 1) - east(x - 1)) * 0.5),
  }
}
export function station(i, j) {
  const z = j * spacing - 72
  return { x: i * spacing + north(z) + 21, z }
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
  const col = Math.round((x - north(z)) / spacing),
    row = Math.round((z - east(x)) / spacing)
  return (col + row * 2 - 1) % 5 === 0
}
export function district(x, z) {
  const i = Math.round((x - north(z)) / spacing),
    j = Math.round((z - east(x)) / spacing)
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
  if (urban(x, z)) return names[(i * 13 + j * 7) & 7] + ' City'
  return (
    names[(i * 13 + j * 7) & 7] + ' ' + places[(i * 3 + j * 5 + (i >> 2)) & 7]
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
      const { u, v, d } = roads(x, z)
      const distance = Math.hypot(x - depot.x, z - depot.z)
      if (d < 14 || distance < 25 || Math.hypot(x, z) < 19) continue
      const inTown = Math.max(abs(u), abs(v)) < 112
      if (inTown && urban(x, z) && rand() < 0.68) {
        add('tower', x, z, 7, 14 + rand() * 31)
        continue
      }
      if ((inTown && d < 55 && rand() < 0.65) || (d < 26 && rand() < 0.12)) {
        add('house', x, z, 7, 0.83 + rand() * 0.34)
        continue
      }
      const canopy =
        0.44 + 0.27 * sin(x / 52 + z / 49) + 0.2 * cos(z / 31 - x / 75)
      if (rand() < canopy) {
        add('pine', x, z, 0.53, 5 + rand() * 12)
        if (!inTown && d > 22 && rand() < 0.6)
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
