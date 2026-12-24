import * as T from 'three'
import { paint, mesh, flat, lit, rng } from './art.js'
import { height, roads, tileSize, nearby, north, urban } from './valley.js'
import { motorPool } from './models.js'
import { fleet } from './fleet.js'
import { depth } from './valley.js'
import { damp } from './vehicle.js'

import { flatbed } from './flatbed.js'
import { street } from './street.js'
import { highway } from './network.js'
import { effects } from './effects.js'
import { orchard } from './orchard.js'
import { marker } from './markers.js'
import { interceptors } from './interceptors.js'
import { tracers } from './tracers.js'
import { debris } from './debris.js'
import { atmosphere } from './sky.js'
function groundMaterial() {
  const grain = paint(512, 512, (c, w, h) => {
    const r = rng(432)
    const pixels = c.createImageData(w, h)
    for (let i = 0; i < w * h; i++) {
      const n = r() * 255
      pixels.data.set([n, n, n, 255], i * 4)
    }
    c.putImageData(pixels, 0, 0)
  })
  grain.wrapS = grain.wrapT = T.RepeatWrapping
  grain.colorSpace = T.NoColorSpace
  // Pack a tangent-space micro-normal and roughness field from tileable grain.
  const pixels = grain.image.getContext('2d').getImageData(0, 0, 512, 512).data
  const data = new Uint8Array(pixels.length)
  for (let i = 0; i < 512 * 512; i++) {
    const n = pixels[4 * i]
    data.set(
      [
        128 + (pixels[4 * ((i + 1) % 262144)] - n) * 0.21,
        128 + (pixels[4 * ((i + 512) % 262144)] - n) * 0.21,
        245,
        120 + n * 0.5,
      ],
      i * 4,
    )
  }
  const surface = new T.DataTexture(data, 512, 512)
  surface.wrapS = surface.wrapT = T.RepeatWrapping
  surface.generateMipmaps = true
  surface.minFilter = T.LinearMipMapLinearFilter
  surface.magFilter = T.LinearFilter
  surface.needsUpdate = true
  const mat = new T.MeshStandardMaterial({ roughness: 0.84 })
  mat.userData = { grain, wet: { value: 0 } }
  mat.onBeforeCompile = (shader) => {
    shader.uniforms.grain = { value: grain }
    shader.uniforms.micro = { value: surface }
    shader.uniforms.wet = mat.userData.wet
    shader.vertexShader =
      'attribute vec3 secondary; varying vec2 terrainCoord; varying vec2 lanes; varying vec3 localRoad;\n' +
      shader.vertexShader.replace(
        '#include <begin_vertex>',
        `#include <begin_vertex>
 localRoad=secondary;lanes=uv;terrainCoord=position.xz;`,
      )
    shader.fragmentShader =
      'uniform sampler2D micro; uniform float wet;uniform sampler2D grain;varying vec2 terrainCoord;varying vec2 lanes; varying vec3 localRoad;\n' +
      shader.fragmentShader
        .replace(
          '#include <color_fragment>',
          `#include <color_fragment>
 vec2 lane=abs(mod(lanes+28.,56.)-28.);
 float d=min(lane.x,lane.y);
 float along=lane.x<lane.y?terrainCoord.y:terrainCoord.x;
 float noise1=texture2D(grain,terrainCoord*.12).r;
 float noise2=texture2D(grain,terrainCoord*.012).r;
 float noise3=texture2D(grain,terrainCoord*.00046).r;
 float noise4=texture2D(grain,terrainCoord*.00008).r;
 vec4 detail=texture2D(micro,terrainCoord*.161);
 float slick=(1.-smoothstep(4.93,5.21,d))*wet;
 float flecks=.6*noise1+.4*noise2;
 vec3 grass=mix(vec3(.034,.086,.033),vec3(.39,.385,.085),noise3*.48+noise4*.61);
 grass*=.42+flecks*1.04;
 vec3 rock=mix(vec3(.24,.15,.076),grass,smoothstep(5.7,7.8,d+noise2*1.8));
 float city=localRoad.z;
 vec2 joint=abs(fract(terrainCoord*.44)-.5);
 vec3 paving=vec3(.29,.295,.312)*(.86+flecks*.23-.20*smoothstep(.47,.5,max(joint.x,joint.y)));
 rock=mix(rock,paving,city);
 vec3 tar=vec3(.094,.103,.12)*(.60+flecks*.63+noise3*.16);
 tar*=1.-.17*exp(-abs(abs(d-2.38)-.85)*3.);
 float aa=clamp(fwidth(d)*.6,.01,.38);
 float edge=1.-smoothstep(.065-aa,.065+aa,abs(d-4.58));
 float dash=(1.-smoothstep(.09-aa,.09+aa,d))*step(4.,mod(along,9.));
 float junction=smoothstep(5.,6.,max(lane.x,lane.y))*smoothstep(4.,5.,localRoad.x);
 tar=mix(tar,vec3(.87,.83,.68),junction*max(edge,dash)*(.68+.35*flecks));
 float crossing=step(7.,max(lane.x,lane.y))*(1.-step(10.,max(lane.x,lane.y)))*step(.48,fract(d));
 tar=mix(tar,vec3(.81,.78,.68),city*crossing*.85);
 float trail=localRoad.y;
 vec3 dust=vec3(.38,.205,.103)*(.45+flecks+noise3*.22-.27*exp(-4.*abs(localRoad.x-1.05)));
 vec3 laneCol=mix(tar*1.14,dust,trail);
 rock=mix(laneCol,rock,smoothstep(3.66-trail,4.14-trail,localRoad.x+(noise2-.5)*trail));
 diffuseColor.rgb=mix(tar,rock,smoothstep(5.06,5.38,d+flecks*.21));
 vec2 lot=terrainCoord-vec2(432.,247.);
 if(abs(lot.x)<30.&&abs(lot.y)<105.){
 float u=lot.x>11.?lot.x-22.:lot.x< -11.?lot.x+22.:lot.x;
 float v=lot.x>11.?lot.y-49.:lot.x< -11.?lot.y+69.:lot.y+3.;
 float arrows=step(1.55,mod(v-abs(u)*.6,3.))*step(abs(u),7.)*step(abs(v),13.);
 diffuseColor.rgb=mix(tar*1.45,vec3(1.,.52,.043),max(arrows,max(step(29.65,abs(lot.x)),step(104.,abs(lot.y)))));
 }
 `,
        )
        .replace(
          '#include <roughnessmap_fragment>',
          `#include <roughnessmap_fragment>
 roughnessFactor=mix(.54+.45*detail.a,.12+detail.a*.23,slick);
 diffuseColor.rgb*=1.-slick*.34;`,
        )
        .replace(
          '#include <normal_fragment_maps>',
          `#include <normal_fragment_maps>
 normal=normalize(normal+mat3(viewMatrix)*vec3(detail.r-.5,0.,detail.g-.5)*(.58-.35*slick));`,
        )
        .replace(
          '#include <opaque_fragment>',
          `outgoingLight+=vec3(.16,.22,.28)*slick*pow(1.-abs(dot(normal,normalize(vViewPosition))),4.);
 #include <opaque_fragment>`,
        )
  }
  return mat
}
function land(i, j, material) {
  const divisions = 48
  const geo = new T.PlaneGeometry(tileSize, tileSize, divisions, divisions)
  const { position, uv } = geo.attributes
  const secondary = new T.BufferAttribute(
    new Float32Array(position.count * 3),
    3,
  )
  geo.setAttribute('secondary', secondary)
  for (let n = 0; n < position.count; n++) {
    const x = (i + 0.5) * tileSize + position.getX(n),
      z = (j + 0.5) * tileSize - position.getY(n)
    position.setXYZ(n, x, height(x, z), z)
    const road = roads(x, z)
    // Clamp the far edge before the signed coordinate flips at watershed boundaries.
    uv.setXY(
      n,
      road.col * 56 + Math.max(-28, Math.min(28, road.u)),
      road.row * 56 + Math.max(-28, Math.min(28, road.v)),
    )
    secondary.setXYZ(n, road.side, Number(road.dirt), Number(urban(x, z)))
  }
  geo.computeVertexNormals()
  const ground = new T.Mesh(geo, material)
  ground.receiveShadow = true
  return ground
}

function trees() {
  // A layered conifer, with irregular drooping tips around each whorl.
  const pos = [],
    color = [],
    rand = rng(765)
  for (let l = 0; l < 7; l++) {
    const y = 0.14 + 0.113 * l,
      rad = 0.212 - l * 0.023
    const ring = Array.from({ length: 21 }, (_, k) => {
      const a = (k * Math.PI * 2) / 21 + l * 3.24,
        r = rad * (0.75 + rand() * 0.33)
      return [Math.sin(a) * r, y + rand() * 0.075, Math.cos(a) * r]
    })
    for (let k = 0; k < 21; k++) {
      const p = ring[k],
        q = ring[(k + 1) % 21]
      pos.push(...p, ...q, 0, Math.min(1, y + 0.3), 0)
      const tone = 0.48 + 0.35 * rand() + l * 0.04
      for (let j = 0; j < 3; j++) color.push(tone, tone, tone)
    }
  }
  const geo = new T.BufferGeometry()
  geo.setAttribute('position', new T.Float32BufferAttribute(pos, 3))
  geo.setAttribute('color', new T.Float32BufferAttribute(color, 3))
  geo.computeVertexNormals()
  return geo
}
function kit() {
  const windows = paint(128, 128, (c) => {
    c.fillStyle = '#fff'
    c.fillRect(0, 0, 128, 128)
    const glass = c.createLinearGradient(0, 0, 0, 128)
    glass.addColorStop(0, '#fafbff')
    glass.addColorStop(0.45, '#a4b5cb')
    glass.addColorStop(0.48, '#8691a3')
    glass.addColorStop(1, '#515663')
    c.fillStyle = glass
    c.fillRect(0, 0, 128, 128)
    c.fillStyle = '#242630'
    c.fillRect(61, 0, 6, 128)
    c.fillRect(0, 42, 128, 5)
  })
  const facade = paint(256, 512, (c) => {
    const random = rng(456)
    c.fillStyle = '#45576a'
    c.fillRect(0, 0, 256, 512)
    for (let y = 0; y < 512; y += 32) {
      c.fillStyle = '#283847'
      c.fillRect(0, y, 256, 4)
      for (let x = 0; x < 256; x += 32) {
        c.fillStyle =
          random() > 0.76 ? '#ffdba2' : random() > 0.5 ? '#829eb1' : '#637b97'
        c.fillRect(x + 3, y + 6, 27, 22)
      }
    }
  })
  const panel = paint(512, 128, (c) => {
    c.fillStyle = '#103450'
    c.fillRect(0, 0, 512, 128)
    c.fillStyle = '#47f9ff'
    c.fillRect(0, 117, 512, 11)
    c.font = 'italic 900 72px Arial'
    c.textAlign = 'center'
    c.fillText('FUEL  +  FIX', 256, 87)
  })
  return {
    blossom: orchard(),
    pane: [
      new T.BoxGeometry(),
      lit(0xffffff, { map: windows, emissiveMap: windows }),
    ],
    facade: [
      new T.BoxGeometry(),
      lit(0xffffff, { map: facade, emissiveMap: facade }),
    ],
    box: [new T.BoxGeometry(), lit(0xffffff)],
    light: [new T.BoxGeometry(), flat(0xffffff)],
    pine: [trees(), lit(0xffffff, { vertexColors: true, side: T.DoubleSide })],
    rock: [new T.DodecahedronGeometry(1), lit(0xffffff, { flatShading: true })],
    roof: [
      new T.ConeGeometry(1, 1, 4).rotateY(Math.PI / 4),
      lit(0xffffff, { flatShading: true }),
    ],
    sign: [
      new T.PlaneGeometry(1, 1),
      flat(0xffffff, { map: panel, side: T.DoubleSide }),
    ],
  }
}

function props(group, assets, items, i, j) {
  const parts = {}
  const transform = new T.Object3D()
  function put(type, color, x, y, z, w, h, d, angle = 0) {
    transform.position.set(x, y, z)
    transform.rotation.y = angle
    transform.scale.set(w, h, d)
    transform.updateMatrix()
    ;(parts[type] ??= []).push([transform.matrix.clone(), color])
  }
  for (const { kind, x, z, y, size: h, shade } of items) {
    if (kind === 'pine') {
      if (
        (shade < 0.18 && Math.sin(x / 73 + z / 81) > 0.05) ||
        (Math.hypot(x, z) < 90 && shade < 0.76)
      ) {
        const w = Math.min(9.4, h)
        put('blossom', 0xffffff, x, y, z, w, w, w, shade * 6.28)
        continue
      }
      if (
        Math.sin(x / 91 + z / 143) + Math.cos(x / 78 - z / 122) > 0.67 &&
        shade > 0.22
      ) {
        const tint =
          shade > 0.76 ? 0xb75322 : shade > 0.49 ? 0xe29a30 : 0x899636
        put(
          'box',
          0x61422c,
          x,
          y + h * 0.28 - 0.45,
          z,
          0.47,
          h * 0.6 + 0.9,
          0.47,
        )
        for (let k = 0; k < 4; k++) {
          put(
            'rock',
            tint,
            x + Math.sin(k * 2) * h * 0.12,
            y + h * (0.46 + 0.079 * k),
            z + Math.cos(k * 2) * h * 0.12,
            h * 0.18,
            h * 0.23,
            h * 0.19,
            k,
          )
        }
        continue
      }
      put('box', 0x553b29, x, y + h * 0.2 - 0.4, z, 0.31, h * 0.48 + 0.6, 0.31)
      put(
        'pine',
        [0x224d38, 0x325937, 0x173f38, 0x4a613a, 0x264936][
          Math.floor(shade * 5)
        ],
        x,
        y - 0.1,
        z,
        h,
        h,
        h,
        shade * 6,
      )
    } else if (kind === 'stone') {
      put('rock', 0x88837a, x, y, z, h * 0.85, h * 0.68, h, shade * 5)
    } else if (kind === 'tower') {
      put('box', 0x48525c, x, y + 1, z, 12.7, 6, 10.7)
      for (const side of [-1, 1]) {
        for (let j = -2; j <= 2; j++) {
          const tint = j === 0 ? 0x9fbedd : shade > 0.51 ? 0xffcd91 : 0x649fc7
          put(
            'pane',
            tint,
            x + j * 2.32,
            y + 1.81,
            z + side * 5.37,
            2.19,
            3.37,
            0.16,
          )
          put(
            'pane',
            tint,
            x + side * 6.37,
            y + 1.81,
            z + j * 1.93,
            0.16,
            3.37,
            1.8,
          )
        }
        put('box', 0x233244, x, y + 3.56, z + side * 5.8, 5, 0.2, 1.42)
      }
      put(
        'facade',
        shade > 0.55 ? 0xd5e7ff : 0xffffff,
        x,
        y + h * 0.5 + 2,
        z,
        11.9,
        h,
        10.15,
      )
      put('box', 0x343949, x, y + h + 2, z, 12.15, 0.6, 10.4)
      put('box', 0x8e959f, x, y + h + 2.9, z, 6, 1.9, 5)
      put(
        'light',
        shade > 0.55 ? 0xffb74a : 0x75f9ff,
        x,
        y + 3.93,
        z,
        12.91,
        0.23,
        10.88,
      )
      if (shade > 0.6) {
        put('box', 0xb6b7bc, x, y + h + 5, z, 0.25, 6, 0.25)
        put('light', 0xff3528, x, y + h + 8, z, 0.4, 0.4, 0.4)
      }
    } else if (kind === 'house') {
      const wall = [0xe6d6bc, 0xb77149, 0xc9c5ad, 0xdbac72, 0x9a5739][
        Math.floor(shade * 5)
      ]
      const modern = shade > 0.78 || shade < 0.16
      const levels = shade > 0.45 ? 2 : 1
      const top = levels * 3 * h + 0.92
      put('box', 0x837468, x, y - 0.45, z, 10 * h, 2.6, 8.6 * h)
      put('box', wall, x, y + top * 0.5, z, 9.8 * h, top, 8.4 * h)
      put('box', 0x5c3927, x, y + top, z, 10.7 * h, 0.38, 9.3 * h)
      if (levels === 2)
        put('box', 0x664536, x, y + 3.6 * h, z, 9.98 * h, 0.19, 8.53 * h)
      for (const a of [-1, 1])
        for (const b of [-1, 1])
          put(
            'box',
            0x664536,
            x + a * 4.87 * h,
            y + top * 0.5,
            z + b * 4.17 * h,
            0.22,
            top,
            0.22,
          )
      if (modern) {
        put('box', 0xc8cec7, x, y + top + 0.35, z, 10.9 * h, 0.43, 9.46 * h)
        put(
          'box',
          wall,
          x + 1.7 * h,
          y + top + 1.16,
          z,
          5.3 * h,
          1.32,
          4.74 * h,
        )
        put(
          'box',
          0x393e46,
          x + 1.7 * h,
          y + top + 1.9,
          z,
          5.5 * h,
          0.17,
          4.96 * h,
        )
        for (const side of [-1, 1]) {
          put(
            'box',
            0x475060,
            x,
            y + 3.28 * h,
            z + side * 4.91 * h,
            9.6 * h,
            0.21,
            1.76 * h,
          )
          for (const edge of [-1, 1])
            put(
              'box',
              0xdac5ab,
              x + edge * 4.51 * h,
              y + 1.46 * h,
              z + side * 5.4 * h,
              0.25,
              h * 3.66,
              0.25,
            )
        }
      } else
        put(
          'roof',
          shade > 0.64 ? 0x46424a : 0x994832,
          x,
          y + top + 1.57 * h,
          z,
          7.75 * h,
          3.2 * h,
          6.65 * h,
        )
      put(
        'box',
        0x75574c,
        x - 2.8 * h,
        y + top + 1.8 * h,
        z,
        0.78,
        3.6 * h,
        0.81,
      )
      for (const sign of [-1, 1]) {
        for (let level = 0; level < levels; level++) {
          for (const side of [-1, 1]) {
            for (const axis of [0, 1]) {
              const dx = (axis ? side * 2.88 : sign * 4.94) * h
              const dz = (axis ? sign * 4.24 : side * 2.15) * h
              const yp = y + (2.12 + level * 3) * h
              put(
                'box',
                0x433a31,
                x + dx,
                yp,
                z + dz,
                axis ? 1.83 : 0.18,
                1.86,
                axis ? 0.18 : 1.83,
              )
              put(
                'pane',
                shade > 0.54 ? 0xffd497 : 0x92adc0,
                x + dx * 1.016,
                yp,
                z + dz * 1.016,
                axis ? 1.52 : 0.15,
                1.5,
                axis ? 0.15 : 1.52,
              )
            }
          }
        }
        put('box', 0x593a2c, x, y + 1.43, z + sign * 4.25 * h, 1.6, 2.9, 0.24)
        put('box', 0x51362b, x, y + 2.94, z + sign * 4.61 * h, 2.48, 0.22, 1.26)
        put(
          'light',
          0xffbe66,
          x + 0.99,
          y + 2.29,
          z + sign * 4.29 * h,
          0.17,
          0.32,
          0.18,
        )
      }
    } else {
      put('box', 0x354959, x, y + 1.45, z, 13.6, 6.7, 11.6)
      put('box', 0x19334e, x, y + 4.85, z, 15, 0.86, 12.8)
      put('light', 0x41ffff, x, y + 4.5, z, 15.1, 0.15, 13)
      for (const s of [-1, 1]) {
        put('box', 0xb5c7cd, x + s * 3.42, y + 1.15, z + 5.83, 5.2, 5.4, 0.15)
        for (let k = 0; k < 4; k++)
          put(
            'box',
            0x738194,
            x + s * 3.42,
            y + k + 0.56,
            z + 5.94,
            5.2,
            0.07,
            0.12,
          )
      }
      put('sign', 0xffffff, x, y + 5.4, z + 6.56, 10.5, 2.61, 1)
      put('sign', 0xffffff, x - 7.65, y + 5.4, z, 10.5, 2.61, 1, -Math.PI / 2)
    }
  }
  // Reflector posts flank the main roads and stop short of junctions.
  for (let z = j * tileSize + 5; z < (j + 1) * tileSize; z += 16) {
    const x = north(z, highway((i + 0.5) * tileSize, z).col)
    if (
      x < i * tileSize ||
      x >= (i + 1) * tileSize ||
      Math.abs(roads(x, z).v) < 13 ||
      roads(x, z).side < 15
    )
      continue
    for (const side of [-1, 1]) {
      const px = x + side * 6
      const y = height(px, z)
      put('box', 0xd9dbcf, px, y + 0.34, z, 0.14, 0.94, 0.14)
      put('box', 0x1a232e, px, y + 0.74, z, 0.15, 0.25, 0.15)
      put('light', 0xffbf50, px, y + 0.76, z, 0.155, 0.083, 0.155)
    }
  }
  for (const [type, records] of Object.entries(parts)) {
    const [geometry, mat] = assets[type]
    const obj = new T.InstancedMesh(geometry, mat, records.length)
    records.forEach(([matrix, color], n) => {
      obj.setMatrixAt(n, matrix)
      obj.setColorAt(n, new T.Color(color))
    })
    obj.castShadow = type !== 'light' && type !== 'sign'
    obj.receiveShadow = true
    group.add(obj)
  }
}

export function landscape(renderer) {
  const scene = new T.Scene()
  scene.fog = new T.FogExp2(0xadc4dc, 0.00485)
  const ambient = new T.HemisphereLight(0xc4ddff, 0x88745e, 1.58)
  const sun = new T.DirectionalLight(0xffdcaa, 2.55)
  sun.castShadow = true
  sun.shadow.mapSize.set(1536, 1536)
  Object.assign(sun.shadow.camera, {
    left: -52,
    right: 52,
    bottom: -52,
    top: 52,
    near: 1,
    far: 260,
  })
  sun.shadow.camera.updateProjectionMatrix()
  sun.shadow.bias = -0.00024
  sun.shadow.normalBias = 0.05
  scene.add(sun, sun.target, ambient)
  const sky = atmosphere(scene, sun, ambient)
  const pool = motorPool(scene),
    fragments = debris(scene),
    shots = tracers(scene),
    responders = interceptors(scene),
    mark = marker(scene)
  const actors = street(scene),
    recovery = flatbed(scene)
  const assets = kit(),
    ground = groundMaterial(),
    tiles = new Map(),
    composite = effects(renderer, scene, ground.userData.grain)
  let lastTile,
    angle,
    lean = 0,
    zoom = 0,
    clearance = 12
  let queue = []
  function buildTile(r, [i, j]) {
    const key = i + ',' + j
    const group = new T.Group()
    group.userData = { i, j }
    group.add(land(i, j, ground))
    props(group, assets, r.query(i, j), i, j)
    scene.add(group)
    tiles.set(key, group)
  }
  function stream(r) {
    const cx = Math.floor(r.x / tileSize),
      cz = Math.floor(r.z / tileSize)
    const current = cx + ',' + cz
    if (current === lastTile) {
      if (queue.length) buildTile(r, queue.shift())
      return
    }
    queue = []
    lastTile = current
    for (const [key, group] of tiles) {
      if (
        Math.abs(group.userData.i - cx) <= 3 &&
        Math.abs(group.userData.j - cz) <= 3
      )
        continue
      group.removeFromParent()
      for (const mesh of group.children) {
        if (mesh.isInstancedMesh) mesh.dispose()
        else mesh.geometry.dispose()
      }
      tiles.delete(key)
    }
    for (let i = cx - 3; i <= cx + 3; i++)
      for (let j = cz - 3; j <= cz + 3; j++) {
        const key = i + ',' + j
        if (tiles.has(key)) continue
        if (Math.abs(i - cx) <= 2 && Math.abs(j - cz) <= 2) buildTile(r, [i, j])
        else queue.push([i, j])
      }
  }
  return (r, keys, t, dt, camera) => {
    stream(r)
    actors(r, keys.rear || keys.orbit)
    fragments(r, keys.reduced)
    shots(r, keys.reduced)
    mark(r)
    const { x, z, heading } = r
    const car = pool(r),
      spec = fleet[r.model],
      air = spec.kind === 'air',
      boat = spec.kind === 'boat'
    const liftY = air
      ? r.altitude
      : boat
        ? depth(x, z) + r.altitude + 0.05 * Math.sin(r.climate.elapsed * 2.2)
        : r.clearance + r.compression
    const y = height(x, z) + liftY,
      dx = Math.sin(heading),
      dz = -Math.cos(heading)
    const grade = Math.atan(
      (height(x + dx * 1.5, z + dz * 1.5) -
        height(x - dx * 1.5, z - dz * 1.5)) /
        3,
    )
    const bank = Math.atan(
      (height(x - dz, z + dx) - height(x + dz, z - dx)) / 2,
    )
    car.position.set(x, y + 0.025, z)
    car.rotation.set(
      (r.clearance > 0 ? r.flightAngle : grade) + r.pitch,
      -heading,
      bank + r.roll,
      'YXZ',
    )
    if (r.walking || air || boat)
      car.rotation.set(r.pitch, -heading, r.roll, 'YXZ')
    if (!r.walking && spec.kind === 'bike')
      car.rotation.z -= r.steer * Math.min(0.41, Math.abs(r.speed) * 0.031)
    const extra = r.walking
      ? -1.8
      : air
        ? 9 * spec.scale
        : spec.kind === 'truck'
          ? (r.model === 'buggy' ? 1 : 3) * spec.scale
          : boat
            ? 2
            : spec.scale * 1.4 - 1.4
    sun.target.position.set(x, y, z)
    sun.position.set(x - 75, y + 61, z - 54)
    if (
      angle === undefined ||
      r.state === 'ready' ||
      Math.abs(angle - heading) > 1
    )
      angle = heading
    angle = damp(angle, heading, keys.reduced ? 18 : 8, dt)
    lean = damp(lean, keys.reduced ? 0 : r.yawRate * 0.053, 6, dt)
    zoom = damp(zoom, [0, -1, 2.2][keys.camera], 6, dt)
    const pace = Math.abs(r.speed) / 56
    const desired =
      6.95 + extra + zoom + pace * 0.45 + Math.max(0, 1.2 - camera.aspect) * 3.1
    let limit = desired
    // Sweep the boom towards the desired position. Retract immediately on
    // obstruction, then ease back out as the car clears the building or tree.
    const view = angle + (keys.rear ? Math.PI : keys.orbit || 0)
    const viewX = -Math.sin(view),
      viewZ = Math.cos(view)
    nearby(x, z, r.query, 24, (item) => {
      if (air || boat || item.kind === 'stone') return
      const rx = item.x - x,
        rz = item.z - z
      if (item.kind === 'pine') {
        const along = rx * viewX + rz * viewZ,
          side = rx * viewZ - rz * viewX
        const rad = Math.max(0.65, item.size * 0.14)
        if (along > 0 && Math.abs(side) < rad)
          limit = Math.min(limit, along - Math.sqrt(rad * rad - side * side))
      } else {
        const w =
          item.kind === 'house'
            ? 5 * item.size
            : item.kind === 'tower'
              ? 6.5
              : 6.9
        const d =
          item.kind === 'house'
            ? 4.4 * item.size
            : item.kind === 'tower'
              ? 5.5
              : 5.9
        for (let a = 1; a < limit; a += 0.4) {
          if (
            Math.abs(rx - viewX * a) < w + 0.4 &&
            Math.abs(rz - viewZ * a) < d + 0.4
          ) {
            limit = a - 0.4
            break
          }
        }
      }
    })
    clearance = Math.max(0.35, Math.min(limit, damp(clearance, desired, 5, dt)))
    const distance = clearance
    const bx = x + viewX * distance,
      bz = z + viewZ * distance
    const lift = Math.max(0, 5 - distance) * 0.65
    const cy =
      Math.max(
        y -
          (air || boat || r.clearance > 0
            ? 0
            : Math.max(-0.18, Math.min(0.18, grade))) *
            distance,
        height(bx, bz),
      ) +
      Math.max(0, extra) * (air ? 0.46 : 0.53) +
      2.58 +
      pace * 0.24 +
      zoom * 0.39 +
      lift
    camera.position.set(bx, cy, bz)
    camera.rotation.set(
      -Math.atan2(cy - y - 1.45, distance),
      -view,
      lean,
      'YXZ',
    )
    camera.fov =
      55 + (keys.reduced ? 0 : pace * 6) + Math.max(0, 1 - camera.aspect) * 22
    camera.updateProjectionMatrix()
    if (air) camera.rotation.x = -0.42
    if (r.tow) {
      car.position.y += r.tow.lift
      if (r.tow.lift > 0.95)
        car.rotation.set(r.tow.truck.grade, -r.tow.truck.heading, 0, 'YXZ')
    }
    if (!keys.reduced && r.impactFx)
      camera.position.y +=
        Math.sin(r.impactFx.age * 54) *
        Math.exp(-r.impactFx.age * 6) *
        r.impactFx.strength *
        0.23
    responders(r, camera, keys.reduced)
    recovery(r.tow, camera)
    const day = sky(r.climate, camera, keys.reduced)
    assets.pane[1].emissive.set(0xffc882).multiplyScalar((1 - day) * 1.25)
    assets.facade[1].emissive.set(0xffcb99).multiplyScalar((1 - day) * 0.68)
    ground.userData.wet.value = r.climate.wet
    composite(camera, r, day, sun, car)
  }
}
