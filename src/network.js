// Long uninterrupted highways plus a locally generated network of side roads.
// Road geometry is shared by the atlas, simulation, renderer and rescue driver.
export const spacing = 896
const { sin, cos, round, abs, min, max, floor } = Math
export function hash(i, j, k = 0) {
  let n =
    Math.imul(i, 374761393) ^ Math.imul(j, 668265263) ^ Math.imul(k, 1442695041)
  n = Math.imul(n ^ (n >>> 13), 1274126177)
  return ((n ^ (n >>> 16)) >>> 0) / 4294967296
}
export function north(z, i = 0) {
  const phase = hash(i, 0) * 6.28
  return (
    i * spacing +
    38 * (1 - cos(z / 135 + phase)) +
    18 * (1 - cos(z / 69 - phase)) +
    48 * sin(-z / 315 + phase) +
    86 * sin(z / 483 + phase * 3) ** 3
  )
}
export function east(x, j = 0) {
  const phase = hash(0, j) * 6.28
  return (
    j * spacing -
    172 +
    42 * sin(x / 128 + phase) +
    21 * sin(x / 67 - phase) +
    93 * sin(x / 442 + phase * 2) ** 3
  )
}
export function highway(x, z) {
  const i = round((x - 48) / spacing),
    j = round((z + 172) / spacing)
  let u = x - north(z, i),
    v = z - east(x, j)
  let col = i,
    row = j
  if (abs(u) > 250) {
    const k = i + Math.sign(u),
      alt = x - north(z, k)
    if (abs(alt) < abs(u)) {
      u = alt
      col = k
    }
  }
  if (abs(v) > 250) {
    const k = j + Math.sign(v),
      alt = z - east(x, k)
    if (abs(alt) < abs(v)) {
      v = alt
      row = k
    }
  }
  return { u, v, col, row, primary: min(abs(u), abs(v)) }
}
export function hub(i, j) {
  let x = i * spacing,
    z = j * spacing - 172
  for (let n = 0; n < 16; n++) {
    x = north(z, i)
    z = east(x, j)
  }
  return { x, z }
}
export const cityAt = (i, j) => (i === 1 && j === 0) || hash(i, j, 23) > 0.69
const regions = new Map()
function region(i, j) {
  const key = i + ',' + j
  if (regions.has(key)) return regions.get(key)
  if (regions.size >= 100) regions.delete(regions.keys().next().value)
  const paths = [],
    bins = new Map()
  let k = 44
  const rand = () => hash(i, j, k++)
  const { x, z } = hub(i, j)
  const X = i * spacing,
    Z = j * spacing - 172
  function path(points, dirt = false) {
    paths.push({ points, dirt })
    for (let m = 1; m < points.length; m++) {
      const [a, b] = points[m - 1],
        [c, d] = points[m],
        dx = c - a,
        dz = d - b
      const seg = { a, b, dx, dz, inv: 1 / (dx * dx + dz * dz || 1), dirt }
      for (
        let u = floor((min(a, c) - 24) / 64);
        u <= floor((max(a, c) + 24) / 64);
        u++
      )
        for (
          let v = floor((min(b, d) - 24) / 64);
          v <= floor((max(b, d) + 24) / 64);
          v++
        ) {
          const id = u * 65536 + v
          if (!bins.has(id)) bins.set(id, [])
          bins.get(id).push(seg)
        }
    }
  }
  const NS = (d) => [north(Z + d, i), Z + d],
    EW = (d) => [X + d, east(X + d, j)]
  function curve(start, end, offset, dirt) {
    const [a, b] = start,
      dx = end[0] - a,
      dz = end[1] - b
    const len = Math.hypot(dx, dz) || 1,
      phase = rand() * 6.28
    path(
      Array.from({ length: 61 }, (_, n) => {
        const t = n / 60,
          f =
            sin(t * Math.PI) *
            (offset + sin(t * 9 + phase) * abs(offset) * 0.62)
        return [a + dx * t + (f * dz) / len, b + dz * t - (f * dx) / len]
      }),
      dirt,
    )
  }
  function loop(cx, cz, w, h, rotation, dirt) {
    const points = Array.from({ length: 81 }, (_, n) => {
      const a = (Math.PI * n) / 40,
        u = w * cos(a),
        v = h * sin(a)
      return [
        cx + u * cos(rotation) - v * sin(rotation),
        cz + v * cos(rotation) + u * sin(rotation),
      ]
    })
    path(points, dirt)
    return points
  }
  const city = cityAt(i, j)
  const choice = rand()
  if (city) {
    const a = (rand() - 0.5) * 1.15
    const project = (u, v) => [
      x + u * cos(a) - v * sin(a),
      z + v * cos(a) + u * sin(a),
    ]
    const block = 54 + round(rand() * 25)
    for (let n = -2; n <= 2; n++) {
      if (n === 0) continue
      path([project(n * block, -2 * block), project(n * block, 2 * block)])
      path([project(-2 * block, n * block), project(2 * block, n * block)])
    }
    if (choice > 0.45) loop(x, z, block * 2.35, block * 2.14, a, false)
  } else if (choice < 0.44) {
    const p = loop(
      X + 239,
      Z + 225,
      120 + rand() * 58,
      74 + rand() * 64,
      rand(),
      false,
    )
    curve(NS(246), p[40], 22, false)
    curve(EW(286), p[60], -36, false)
  } else if (choice < 0.8) {
    curve(NS(-295), EW(-333), -90, false)
    curve(NS(340), EW(320), 63, false)
  }
  // Some regions stay wild for long stretches. Others have inter-district shortcuts.
  if (rand() < 0.58)
    curve(
      EW(245),
      [north(Z + spacing - 208, i + 1), Z + spacing - 208],
      (rand() - 0.5) * 260,
      false,
    )
  if (rand() < 0.76) {
    const sign = rand() < 0.5 ? -1 : 1
    const end = [
      X + sign * spacing * (0.35 + rand() * 0.29),
      Z - 180 - rand() * 207,
    ]
    curve(NS(-65 - rand() * 180), end, sign * (56 + rand() * 127), true)
    if (rand() > 0.36) {
      const lookout = [
        end[0] + sign * (132 + rand() * 181),
        end[1] - rand() * 234,
      ]
      curve(end, lookout, rand() * 122 - 55, true)
      if (rand() > 0.49)
        loop(...lookout, 33 + rand() * 41, 25 + rand() * 20, rand() * 3, true)
    }
    if (rand() < 0.65) curve(end, EW(sign * 572), -67 * sign, true)
    else loop(...end, 68, 42, rand(), true)
  }
  if (rand() > 0.62) {
    const start = NS(198 + rand() * 150)
    curve(
      start,
      [X - spacing + 270, east(X - spacing + 270, j + 1)],
      rand() * 200 - 105,
      false,
    )
  }
  const lake =
    i === 0 && j === 0
      ? { x: -134, z: -56, rx: 86, rz: 49 }
      : rand() < 0.62
        ? { x: X - 335, z: Z + 344, rx: 58 + 66 * rand(), rz: 47 + 55 * rand() }
        : null
  const result = { paths, bins, lake }
  regions.set(key, result)
  return result
}
export function regionsNear(x, z, range, visit) {
  for (
    let i = Math.ceil((x - range - 1100) / spacing);
    i <= floor((x + range + 865) / spacing);
    i++
  )
    for (
      let j = Math.ceil((z + 172 - range - 1060) / spacing);
      j <= floor((z + 172 + range + 840) / spacing);
      j++
    )
      visit(region(i, j), i, j)
}
// Cache only neighbourhoods near the driver, even after long journeys.
const buckets = new Map()
function bucket(x, z) {
  const u = floor(x / 64),
    v = floor(z / 64),
    key = u + ',' + v
  let data = buckets.get(key)
  if (!data) {
    if (buckets.size > 2048) buckets.delete(buckets.keys().next().value)
    data = { segments: [], lake: null }
    regionsNear(u * 64 + 32, v * 64 + 32, 32, ({ bins, lake }) => {
      const list = bins.get(u * 65536 + v)
      if (list) data.segments.push(...list)
      if (
        lake &&
        abs(lake.x - u * 64 - 32) < lake.rx * 1.65 + 36 &&
        abs(lake.z - v * 64 - 32) < lake.rz * 1.65 + 36
      )
        data.lake = lake
    })
    buckets.set(key, data)
  }
  return data
}
export function lakeAt(x, z) {
  return bucket(x, z).lake
}
// Four lanes along the Pine City arterial. Taper back to two at either end.
export function boulevard(x, z) {
  return max(
    0,
    min(1, (x - 590) / 75, (1630 - x) / 75, (42 - abs(z - east(x))) / 20),
  )
}
export function roads(x, z) {
  const main = highway(x, z)
  const { segments, lake } = bucket(x, z)
  let side = 24,
    sx,
    sz,
    segment
  for (const s of segments) {
    const t = min(1, max(0, ((x - s.a) * s.dx + (z - s.b) * s.dz) * s.inv))
    const px = s.a + s.dx * t,
      pz = s.b + s.dz * t
    const d = (x - px) ** 2 + (z - pz) ** 2
    if (d < side * side) {
      side = Math.sqrt(d)
      sx = px
      sz = pz
      segment = s
    }
  }
  const primary = min(abs(main.u), abs(main.v))
  const dirt = segment?.dirt ?? false
  const d = min(primary, side + (dirt ? 2.2 : 1.1))
  return { ...main, d, primary, side, dirt, sx, sz, segment, lake }
}
export function onRoad(x, z) {
  const { u, v, side, sx, sz, primary, segment, col, row } = roads(x, z)
  if (segment && !segment.dirt && side < primary)
    return { x: sx, z: sz, heading: Math.atan2(segment.dx, -segment.dz) }
  if (abs(u) <= abs(v))
    return {
      x: x - u,
      z,
      heading: Math.atan((north(z - 1, col) - north(z + 1, col)) * 0.5),
    }
  return {
    x,
    z: z - v,
    heading:
      Math.PI / 2 + Math.atan((east(x + 1, row) - east(x - 1, row)) * 0.5),
  }
}
