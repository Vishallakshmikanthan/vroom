import * as T from 'three'
export function rng(seed) {
  return () => {
    seed = (seed * 16807) % 2147483647
    return seed / 2147483647
  }
}
export function paint(w, h, draw) {
  const c = document.createElement('canvas')
  c.width = w
  c.height = h
  draw(c.getContext('2d'), w, h)
  const map = new T.CanvasTexture(c)
  map.colorSpace = T.SRGBColorSpace
  return map
}
export const flat = (color, options) =>
  new T.MeshBasicMaterial({ color, ...options })
export const lit = (color, options) =>
  new T.MeshLambertMaterial({ color, ...options })
export function mesh(parent, geometry, material, x = 0, y = 0, z = 0) {
  const obj = new T.Mesh(geometry, material)
  obj.position.set(x, y, z)
  parent.add(obj)
  return obj
}
export function box(parent, material, w, h, d, ...at) {
  return mesh(parent, new T.BoxGeometry(w, h, d), material, ...at)
}
const halo = paint(128, 128, (c) => {
  const g = c.createRadialGradient(64, 64, 0, 64, 64, 64)
  for (const [point, a] of [
    [0, 1],
    [0.06, 0.85],
    [0.15, 0.45],
    [0.35, 0.17],
    [0.65, 0.05],
    [1, 0],
  ])
    g.addColorStop(point, 'rgba(255,255,255,' + a + ')')
  c.fillStyle = g
  c.fillRect(0, 0, 128, 128)
})
export function glow(parent, x, y, z, w, h, color, opacity = 1) {
  const s = new T.Sprite(
    new T.SpriteMaterial({
      map: halo,
      color,
      transparent: true,
      opacity,
      depthWrite: false,
      blending: T.AdditiveBlending,
    }),
  )
  s.position.set(x, y, z)
  s.scale.set(w, h, 1)
  parent.add(s)
  return s
}
export function strip(parent, mat, rows) {
  const geo = new T.BufferGeometry(),
    pos = [],
    uv = [],
    ids = []
  const count = rows[0].length
  rows.forEach((row, i) =>
    row.forEach(([x, y, z, u, v], j) => {
      const n = i * count + j
      pos.push(x, y, z)
      uv.push(u ?? j / (count - 1), v ?? i / (rows.length - 1))
      if (i * j) ids.push(n - count - 1, n - count, n, n - count - 1, n, n - 1)
    }),
  )
  geo.setAttribute('position', new T.Float32BufferAttribute(pos, 3))
  geo.setAttribute('uv', new T.Float32BufferAttribute(uv, 2))
  geo.setIndex(ids)
  geo.computeVertexNormals()
  mat.side = T.DoubleSide
  return mesh(parent, geo, mat)
}
