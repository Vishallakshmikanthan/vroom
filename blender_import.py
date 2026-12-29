"""Run in Blender: Scripting tab, open this file, set PATH, Run. 1 unit = 1 m."""
import bpy, json
PATH = r"C:\path\to\chennai_game_data.json"   # change this
CENTER, RADIUS = (13.0418, 80.2341), 800      # T. Nagar, metres. Start small.

data = json.load(open(PATH, encoding="utf-8"))
olat, olon = data["origin_latlon"]
import math
cx = (CENTER[1]-olon)*111320*math.cos(math.radians(olat))
cy = (CENTER[0]-olat)*110574

def collection(name):
    c = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(c)
    return c

for layer, records in data["layers"].items():
    col = collection(layer)
    for r in records:
        x, y = r["pos"][0]-cx, r["pos"][1]-cy
        if x*x + y*y > RADIUS*RADIUS: continue
        pts = [(p[0]-cx, p[1]-cy) for p in r["outline"]]
        name = r["name"] or r["id"]
        if len(pts) > 1:
            closed = len(pts) > 3 and pts[0] == pts[-1]
            if closed: pts = pts[:-1]
            n = len(pts)
            is_building = layer == "buildings" and closed
            verts = [(a, b, 0) for a, b in pts]
            faces, edges = [], []
            if is_building:
                h = r["height_m"] or 7.0              # assumed when OSM has none
                verts += [(a, b, h) for a, b in pts]
                faces = [(i, (i+1)%n, (i+1)%n+n, i+n) for i in range(n)]
                faces.append(tuple(range(n, 2*n)))
            else:
                edges = [(i, i+1) for i in range(n-1)] + ([(n-1, 0)] if closed else [])
            me = bpy.data.meshes.new(name)
            me.from_pydata(verts, edges, faces)
            me.update()
            ob = bpy.data.objects.new(name, me)
        else:
            ob = bpy.data.objects.new(name, None)     # marker for a point place
            ob.location = (x, y, 0)
            ob.empty_display_size = 3
            ob.show_name = bool(r["brand_match"])
        ob["osm_id"] = r["id"]
        ob["brand"] = r["brand_match"] or ""
        col.objects.link(ob)
