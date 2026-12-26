extends SceneTree
## Rebuild the default crowns with Godot --headless --script tools/bake_canopy.gd.
## The crowns have a ground pivot. UV.x measures distance to each tuft's
## edge. Negative UV.x marks wood. UV.x from 2 to 3 marks pine sprays, 4 to 5 broadleaf fans.
## Wood uses UV.x of -1 on branches, -2 on roots and -3 on trunks.
## UV.y holds height above soil on the roots and trunk, and wash on leaves.
## UV2 carries the brush coordinates.

const DIR := "res://Assets/Terrain/"
const SIZE := 512
var rng := RandomNumberGenerator.new()
var vertices := PackedVector3Array()
var normals := PackedVector3Array()
var uv := PackedVector2Array()
var wrap := PackedVector2Array()
var indices := PackedInt32Array()
var paint := Image.create_empty(SIZE, SIZE, false, Image.FORMAT_RGBA8)
var failed := false


func save_asset(asset: Resource, path: String):
	var err := ResourceSaver.save(asset, DIR + path + ".res", ResourceSaver.FLAG_COMPRESS)
	if err != OK:
		failed = true
		push_error(error_string(err))


func _initialize():
	rng.seed = 591070
	# Build broken foliage from layers of strokes, then short fans of leaves.
	# R groups of light, G pigment, B glints, A breakup of the silhouette.
	paint.fill(Color(0.44, 0.46, 0, 0.28))
	for i in 640:
		var p := Vector2(rng.randf(), rng.randf()) * SIZE
		var tone := rng.randf()
		var angle := rng.randf_range(-0.9, 0.6)
		stroke(p, angle, rng.randf_range(17, 44), 0.58, Color(tone, tone, 0, tone), 0.84)
	for i in 1350:
		var p := Vector2(rng.randf(), rng.randf()) * SIZE
		var angle := rng.randf_range(-2.6, 0.45)
		var tone := rng.randf_range(0.10, 0.94)
		for j in rng.randi_range(4, 10):
			var a := angle + rng.randf_range(-0.88, 0.88)
			var center := p + Vector2.from_angle(a) * rng.randf_range(1.0, 16.0)
			var base := paint.get_pixel(int(center.x) & (SIZE - 1), int(center.y) & (SIZE - 1))
			var leaf := clampf(tone + rng.randf_range(-0.2, 0.2), 0.02, 1.0)
			var glint := rng.randf_range(0.4, 1.0) if leaf > 0.72 and rng.randf() < 0.35 else 0.0
			stroke(center, a, rng.randf_range(3.5, 9.0), rng.randf_range(0.24, 0.52),
				Color(base.r, leaf, glint, 0.36 + leaf * 0.64), 0.95)
	paint.generate_mipmaps()
	save_asset(ImageTexture.create_from_image(paint), "canopy_marks")

	# Resume the original sequence at each crown so new pine strokes never move broadleaf branches.
	var states := [6864818505395930824, -349671288411607730, 530024357005347866]
	for variant in 3:
		rng.state = states[variant]
		vertices.clear()
		uv.clear()
		wrap.clear()
		normals.clear()
		indices.clear()
		match variant:
			0: spreading()
			1: spire()
			2: forked()
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = vertices
		arrays[Mesh.ARRAY_NORMAL] = normals
		arrays[Mesh.ARRAY_TEX_UV] = uv
		arrays[Mesh.ARRAY_TEX_UV2] = wrap
		arrays[Mesh.ARRAY_INDEX] = indices
		var mesh := ArrayMesh.new()
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
		save_asset(mesh, "canopy_crown_" + str(variant))
	paint_sprays()
	paint_fans()
	paint_bark()
	print("Canopy bake finished")
	quit(int(failed))


# A seamless wrap of split bark. Red holds the planes, green the brush
# pressure, blue the broken sunlit edges and alpha the moss patches.
func paint_bark():
	rng.seed = 618722
	paint.fill(Color(0.44, 0.47, 0.0, 0.0))
	for i in 340:
		var p := Vector2(rng.randf(), rng.randf()) * SIZE
		var tone := rng.randf_range(0.06, 0.92)
		stroke(p, 1.57 + rng.randf_range(-0.21, 0.21), rng.randf_range(32, 83),
			rng.randf_range(0.11, 0.33), Color(tone, 0.51, 0, 0), 0.82)
	# Interrupted cuts with a narrow lip on one side.
	for i in 175:
		var p := Vector2(rng.randf(), rng.randf()) * SIZE
		var angle := 1.57 + rng.randf_range(-0.15, 0.15)
		for j in rng.randi_range(2, 6):
			var length := rng.randf_range(9, 34)
			var w := rng.randf_range(0.055, 0.16)
			angle = lerpf(angle, 1.57, 0.4) + rng.randf_range(-0.24, 0.24)
			stroke(p, angle, length, w, Color(0.09, 0.13, 0, 0), 0.83)
			stroke(p + Vector2(length * w + 1.3, -3.0), angle + 0.04, length * 0.82,
				0.11, Color(0.76, 0.85, 0.52, 0), 0.86)
			p += Vector2.from_angle(angle) * length * 1.28
	# Grain curls around a few old branch scars.
	for i in 6:
		var p := Vector2(rng.randf(), rng.randf()) * SIZE
		var size := rng.randf_range(0.48, 1.15)
		for j in 5:
			var ink := Color(0.79, 0.68, 0.26, 0) if j % 2 else Color(0.09, 0.18, 0, 0)
			stroke(p + Vector2(j, j * 1.5), 1.56, size * (41 - 8 * j), 0.49, ink, 0.82)
	for i in 1750:
		var p := Vector2(rng.randf(), rng.randf()) * SIZE
		var ink := paint.get_pixelv(Vector2i(p))
		ink.g = rng.randf()
		ink.b = maxf(ink.b, (ink.g - 0.72) * 2.9)
		stroke(p, 1.52 + rng.randf_range(-0.64, 0.64), rng.randf_range(3, 15),
			rng.randf_range(0.18, 0.45), ink, 0.91)
	for i in 46:
		var p := Vector2(rng.randf(), rng.randf()) * SIZE
		for j in 34:
			var d := Vector2(rng.randfn() * 13, rng.randfn() * 21)
			var ink := paint.get_pixel(int(p.x + d.x) & (SIZE - 1), int(p.y + d.y) & (SIZE - 1))
			ink.a = rng.randf_range(0.61, 1.0)
			stroke(p + d, rng.randf_range(-1.55, 0.65), rng.randf_range(3, 12), 0.64, ink, 0.93)
	# Warp both edges of each stroke together. Integer periods keep the seam closed.
	var flat := paint.duplicate() as Image
	for y in SIZE:
		for x in SIZE:
			var a := TAU * x / SIZE
			var b := TAU * y / SIZE
			var bend := 9.0 * sin(2.0 * b - a) + 4.0 * sin(3.0 * b + 5.0 * a) + 1.6 * cos(9.0 * b - 3.0 * a)
			paint.set_pixel(x, y, flat.get_pixel((x + roundi(bend)) & (SIZE - 1), y))
	paint.generate_mipmaps()
	save_asset(ImageTexture.create_from_image(paint), "canopy_bark")


func stroke(p: Vector2, a: float, radius: float, width: float, ink: Color, strength: float):
	var along := Vector2.from_angle(a) / radius
	var across := along.orthogonal() / width
	var span := ceili(radius)
	for y in range(-span, span + 1):
		for x in range(-span, span + 1):
			var q := Vector2(x, y)
			var u := q.dot(along)
			var v := q.dot(across) + 0.22 * u * u
			var d := u * u + v * v * (1.0 + u * 0.65)
			if d >= 1.0:
				continue
			var ix := (int(p.x) + x) & (SIZE - 1)
			var iy := (int(p.y) + y) & (SIZE - 1)
			var alpha := strength * minf(1.0, (1.0 - d) * 3.8)
			paint.set_pixel(ix, iy, paint.get_pixel(ix, iy).lerp(ink, alpha))


# Sweep uneven rings through the branch junctions. Each root pulls a ridge
# out of the lower rings. Its bearing, length and sideways bend are in roots.
func trunk(path: Array[Vector3], radii: Array[float], roots: Array[Vector3]):
	const SIDES := 10
	var length := 0.0
	for i in path.size():
		var p := path[i]
		if i > 0:
			length += p.distance_to(path[i - 1])
		var start := vertices.size()
		var flare := 1.0 - smoothstep(0.02, 0.86, p.y)
		var axis := (path[mini(i + 1, path.size() - 1)] - path[maxi(i - 1, 0)]).normalized()
		var right := Vector3.RIGHT.slide(axis).normalized()
		var across := right.cross(axis)
		for j in SIDES + 1:
			# Duplicate the seam for one full wrap of the brush around the tree.
			var u := float(j) / SIDES
			var a := TAU * u + 0.16 * sin(2.1 * p.y) + 0.11 * sin(TAU * 3.0 * u)
			var flute := 0.0
			for root in roots:
				flute += smoothstep(0.84, 1.0, cos(a - root.x)) * root.y
			var r := radii[i] * (1.0 + 0.09 * sin(3.0 * a + p.y) + 0.06 * cos(5.0 * a - p.y * 2.4)
				+ 0.38 * flute * flare)
			var n := right * cos(a) + across * sin(a)
			var point := p + n * r
			vertices.append(point)
			normals.append((n + Vector3.UP * (0.04 + 0.36 * flare)).normalized())
			uv.append(Vector2(-3.0, point.y))
			wrap.append(Vector2(u, length * 0.48 + 0.033 * cos(3.0 * a)))
			if i > 0 and j > 0:
				join_strip(start + j, SIDES + 1)
	for i in roots.size():
		var root := roots[i]
		var reach := root.y
		var turn := root.z
		var span := radii[1] * (0.49 + 0.22 * reach)
		var dir := radial(root.x, 1, 0)
		var side := radial(root.x + PI * 0.5, 1, 0)
		# Displace the crests and vary where they sink into the soil.
		var joint := dir * (reach * 0.5) + side * (turn * 0.31)
		var toe := dir * (reach * 0.72) + side * turn
		var start := path[3]
		start.y = 0.0
		var crown := 0.39 + 0.17 * sin(5.0 * root.x) + 0.13 * reach
		var knuckle := 0.5 + 0.5 * cos(root.x * 7.5)
		var end := dir * reach + side * (turn * (0.5 + knuckle))
		root_ridge([start + dir * 0.065, dir * 0.235, dir * 0.37 - side * turn * 0.16,
				joint, joint.lerp(toe, 0.54) + side * turn * 0.12, toe, toe.lerp(end, 0.51), end], span,
			[crown, crown * 0.68, span * 0.97, span * (0.29 + knuckle * 0.31),
				span * 0.31, span * (0.41 - knuckle * 0.35), span * 0.12, -0.09], root.x)
		if reach > 1.31:
			var fork := radial(root.x - signf(turn) * 0.57, reach * 0.43, 0)
			root_ridge([joint - dir * 0.05, joint + fork * 0.31, joint + fork * 0.62 - side * turn * 0.18,
					joint + fork + side * turn * 0.34],
				span * 0.39, [span * 0.34, span * 0.23, span * 0.14, -0.06], root.x + 0.26)


func join_strip(m: int, stride: int):
	indices.append_array(PackedInt32Array([m - stride - 1, m - 1, m, m - stride - 1, m, m - stride]))


# The outer vertices stay below the surface. Only the raised back shows.
# Along the ridge the trunk's vertical strokes turn and follow the grain.
func root_ridge(path: Array[Vector3], span: float, heights: Array[float], offset: float):
	var length := 0.0
	for i in path.size():
		if i > 0:
			length += path[i].distance_to(path[i - 1])
		var dir := (path[mini(i + 1, path.size() - 1)] - path[maxi(i - 1, 0)]).normalized()
		var side := dir.cross(Vector3.UP)
		var t := float(i) / (path.size() - 1)
		var width := span * (1.04 - 0.92 * t) * (1.0 + 0.13 * sin(13.0 * t + offset))
		for j in 5:
			var x := float(j - 2) * 0.5
			var shoulder := 1.0 - x * x * (1.0 + 0.24 * sin(offset + 7.0 * t) * x)
			var p := path[i] + side * (x * width)
			p.y = heights[i] * shoulder if absf(x) < 1.0 else -0.12
			vertices.append(p)
			normals.append((Vector3.UP * (1.05 - absf(x)) + side * x + dir * 0.29).normalized())
			uv.append(Vector2(-2.0, p.y))
			wrap.append(Vector2(offset / TAU + x * span, 0.28 - length * 0.55))
			if i > 0 and j > 0:
				join_strip(vertices.size() - 1, 5)


func radial(a: float, reach: float, y: float) -> Vector3:
	return Vector3(cos(a) * reach, y, sin(a) * reach)


# Tangents at the bends keep the rings joined as a branch changes direction.
func branch(path: Array[Vector3], width: float, tip: float, sides := 4):
	# Interpolate the larger bends through the original twig sockets.
	if path.size() > 3:
		var curve: Array[Vector3] = [path[0]]
		for i in range(1, path.size()):
			var p := path[maxi(0, i - 2)]
			var q := path[mini(path.size() - 1, i + 1)]
			var mid := path[i - 1].cubic_interpolate(path[i], p, q, 0.5)
			# Skip extra rings on straight sections.
			if mid.distance_to(path[i - 1].lerp(path[i], 0.5)) > 0.035:
				curve.append(mid)
			curve.append(path[i])
		path = curve
	var side := Vector3.FORWARD
	var length := 0.0
	for i in path.size():
		if i > 0:
			length += path[i].distance_to(path[i - 1])
		var axis := (path[mini(i + 1, path.size() - 1)] - path[maxi(i - 1, 0)]).normalized()
		if absf(side.dot(axis)) > 0.99:
			side = Vector3.UP if absf(axis.y) < 0.9 else Vector3.RIGHT
		var face := axis.cross(side).normalized()
		side = face.cross(axis)
		var radius := lerpf(width, tip, float(i) / (path.size() - 1))
		for j in sides + 1:
			var u := float(j) / sides
			var n := side * cos(TAU * u) + face * sin(TAU * u)
			vertices.append(path[i] + n * radius)
			normals.append(n)
			uv.append(Vector2(-1.0, 1.0))
			wrap.append(Vector2(u, path[0].y + length * 0.95))
			if i > 0 and j > 0:
				join_strip(vertices.size() - 1, sides + 1)


# Each terminal twig carries overlapping leaves at different inclinations.
# Leave open space along the older wood, especially across the fork.
func leaf_cluster(joint: Vector3, bearing: float, span: float):
	var count := 5 if span > 1.0 else (4 if span > 0.62 else 3)
	for i in count:
		var a := bearing + (i + rng.randf_range(-0.22, 0.22)) * TAU / count
		var reach := span * rng.randf_range(0.83, 1.21)
		var fall := span * rng.randf_range(-0.31, 0.56)
		bough(joint, a, reach, span * rng.randf_range(0.67, 0.96), fall, true)
	# Broken upper leaves tilt up to catch light over the shoulder.
	if span > 0.64:
		bough(joint, bearing + 0.68, span * 0.79, span * 0.77, -span * 0.44, true)


func twig(start: Vector3, end: Vector3, span: float):
	var dir := end - start
	var a := atan2(dir.z, dir.x)
	var bend := start.lerp(end, 0.63) + radial(a + 1.57, span * 0.16, -0.12)
	branch([start, bend, end], 0.063 * span, 0.022 * span, 3)
	leaf_cluster(end, a, span)
	if span > 0.70:
		# Small offshoots open to the side of the main leaf group.
		var side := a - 1.36
		var shoot := bend + radial(side, span * 0.84, 0.26)
		branch([bend, shoot], 0.028, 0.012, 3)
		bough(shoot, side, 0.51, 0.41, 0.13, true)
		bough(shoot, a + 0.35, 0.39, 0.34, -0.16, true)


func spreading():
	# A heavy, windswept tree with a long low limb and a lifted back crown.
	var crotch := Vector3(0.27, 1.62, 0.09)
	var elbow := Vector3(-0.31, 2.53, 0.16)
	var high := Vector3(-0.57, 3.48, -0.41)
	var top := Vector3(-0.23, 4.00, -0.77)
	trunk([Vector3.DOWN * 0.25, Vector3.ZERO, Vector3(0.035, 0.21, -0.016),
			Vector3(0.068, 0.49, -0.051), Vector3(0.14, 0.75, 0.0), Vector3(0.27, 1.22, 0.05),
			crotch, Vector3(0.065, 2.04, 0.19), elbow, Vector3(-0.29, 2.91, -0.19), high, top],
		[0.36, 0.31, 0.264, 0.236, 0.208, 0.188, 0.202, 0.148, 0.133, 0.094, 0.067, 0.031],
		[Vector3(0.18, 1.68, -0.22), Vector3(1.22, 1.06, 0.19), Vector3(2.02, 1.44, 0.27),
			Vector3(3.39, 1.61, -0.32), Vector3(4.12, 1.02, 0.17), Vector3(5.23, 1.29, 0.24)])
	leaf_cluster(top, -0.96, 1.18)
	twig(high, Vector3(-1.41, 3.86, -1.01), 0.75)

	var low := Vector3(1.18, 2.19, 0.38)
	var end := Vector3(2.04, 2.82, 0.58)
	branch([crotch, Vector3(0.57, 2.0, 0.30), low, Vector3(1.79, 2.28, 0.44), end], 0.113, 0.032)
	leaf_cluster(end, 0.27, 1.06)
	twig(low, Vector3(1.17, 3.17, 1.39), 0.72)
	twig(low, Vector3(1.82, 2.69, -0.36), 0.51)

	var west := Vector3(-1.15, 2.84, 0.54)
	var spur := Vector3(-1.92, 3.44, 0.41)
	branch([elbow, west, Vector3(-1.54, 3.29, 0.62), spur], 0.105, 0.035)
	leaf_cluster(spur, 2.93, 0.98)
	twig(west, Vector3(-1.38, 3.05, 1.66), 0.82)
	twig(elbow, Vector3(-0.26, 3.60, 1.52), 0.50)

	var back := Vector3(0.66, 3.17, -1.28)
	var rear_tip := Vector3(1.27, 3.30, -1.68)
	branch([elbow, Vector3(0.32, 2.71, -0.45), back, rear_tip], 0.096, 0.036)
	leaf_cluster(rear_tip, -1.18, 1.01)
	twig(back, Vector3(0.27, 3.53, -1.98), 0.58)
	twig(spur, Vector3(-2.38, 3.28, -0.32), 0.53)
	twig(high, Vector3(0.37, 4.00, -0.18), 0.56)


# Four broadleaf silhouettes. The dark wash joins leaves near the stem.
# Broken groups of paired marks leave transparent notches at the edge.
func paint_fans():
	rng.seed = 18243
	var clear := Color(0.37, 0.38, 0, 0)
	paint.fill(clear)
	for tile in 4:
		var origin := Vector2(tile % 2, tile / 2) * 256.0
		var stem := origin + Vector2(128, 16)
		var lean := rng.randf_range(-0.26, 0.26)
		for i in 6:
			stroke(stem + Vector2(lean * i * 9, 34 + 16 * i), 1.57 - lean, 41, 0.74, Color(0.27, 0.31, 0, 1), 1.0)
		for i in 10:
			var angle := 0.46 + i * 0.25 + rng.randf_range(-0.18, 0.18)
			var length := rng.randf_range(0.74, 1.05)
			var hub := origin + Vector2(128 + 83 * cos(angle) * length, 47 + 135 * sin(angle) * length)
			var pivot := stem.lerp(hub, 0.58)
			var a := (hub - stem).angle()
			var tint := rng.randf_range(0.28, 0.76)
			stroke(pivot, a, stem.distance_to(hub) * 0.51, 0.41, Color(tint, 0.35, 0, 1), 0.98)
			# Short leaf strokes cross the underpainting inside the crown.
			for j in 17:
				var mid := pivot + Vector2(rng.randf_range(-16, 16), rng.randf_range(-20, 21))
				var turn := a + rng.randf_range(-1.26, 1.26)
				var light := clampf(tint + rng.randf_range(-0.16, 0.31), 0.1, 0.94)
				stroke(mid, turn, rng.randf_range(6, 17), 0.48, Color(tint, light, maxf(0.0, light - 0.67), 1), 0.94)
			for j in 5:
				var direction := angle + rng.randf_range(-1.55, 1.55)
				var fan := hub + Vector2.from_angle(direction) * rng.randf_range(7, 30)
				fan = (fan - origin).clamp(Vector2(27, 32), Vector2(229, 226)) + origin
				var value := clampf(tint + rng.randf_range(-0.16, 0.16), 0.12, 0.78)
				stroke(fan, direction, 22, 0.70, Color(value, value, 0, 1), 1.0)
				for k in 12:
					var turn := direction + rng.randf_range(-1.31, 1.31)
					var p := fan + Vector2.from_angle(turn) * rng.randf_range(2, 21)
					var d := rng.randf_range(5, 13)
					var light := clampf(value + rng.randf_range(-0.18, 0.26), 0.04, 0.92)
					var pigment := Color(value, light, maxf(0, light - 0.58), 1)
					stroke(p, turn, d, rng.randf_range(0.41, 0.78), pigment, 0.96)
					if k % 3 == 0:
						pigment.g = minf(1.0, light + 0.21)
						pigment.b *= 1.45
						stroke(p + Vector2(-2, 3), turn + 0.65, d * 0.75, 0.34, pigment, 1.0)
		# Overlap lighter, short dabs across the middle of the silhouette.
		for i in 24:
			var mid := origin + Vector2(rng.randf_range(82, 174), rng.randf_range(47, 154))
			var a := rng.randf_range(0.1, 2.9)
			var tint := rng.randf_range(0.23, 0.76)
			for k in 6:
				var p := mid + Vector2.from_angle(a) * (k - 3) * 3.8
				if paint.get_pixelv(Vector2i(p)).a < 0.55:
					continue
				var turn := a + (0.85 if k % 2 == 0 else -0.85)
				var light := clampf(tint + rng.randf_range(-0.16, 0.34), 0.1, 1.0)
				stroke(p, turn, rng.randf_range(6.0, 12.0), 0.54, Color(tint, light, maxf(light - 0.68, 0), 1), 0.93)
	clear_gutters()
	paint.generate_mipmaps()
	save_asset(ImageTexture.create_from_image(paint), "canopy_fans")


# Paint four sprays. The stem runs down the middle from root to tip.
# A stroke group shares one shade so a whole spray still reads at distance.
func paint_sprays():
	rng.seed = 7319
	paint.fill(Color(0.38, 0.38, 0, 0))
	for tile in 4:
		var start := Vector2(tile % 2, tile / 2) * 256.0
		var stem := start + Vector2(128, 24)
		var lean := rng.randf_range(-18.0, 18.0)
		# Dark underpainting holds the centre together as the texture shrinks.
		for i in 13:
			var t := float(i) / 12.0
			var p := stem + Vector2(lean * t, 28.0 + 151.0 * t)
			var breadth := 19.0 + 45.0 * sin(PI * pow(t, 0.68))
			stroke(p, 1.57, 29.0, breadth / 29.0, Color(0.33, 0.35, 0, 1), 1.0)
		for i in 24:
			var t := (i + rng.randf_range(0.0, 0.9)) / 24.0
			var side := -1.0 if i % 2 == 0 else 1.0
			var root := stem + Vector2(lean * t, 4.0 + 143.0 * t)
			var extent := 22.0 + 65.0 * sin(PI * pow(t, 0.68))
			var tip := root + Vector2(side * extent * rng.randf_range(0.74, 1.02), rng.randf_range(40, 57))
			var value := rng.randf_range(0.23, 0.74)
			var angle := (tip - root).angle()
			stroke(root.lerp(tip, 0.51), angle, root.distance_to(tip) * 0.55, 0.263, Color(value, 0.38, 0, 1), 1.0)
			for j in 15:
				var f := rng.randf_range(0.10, 0.94)
				var mid := root.lerp(tip, f) + Vector2(0, rng.randf_range(-10, 14))
				var a := lerpf(angle, 1.57, rng.randf_range(-0.07, 0.63))
				var length := rng.randf_range(8, 22)
				var light := clampf(value + rng.randf_range(-0.16, 0.19), 0.0, 1.0)
				var ink := Color(value, light, maxf(0, light - 0.64), 1.0)
				stroke(mid, a, length, rng.randf_range(0.13, 0.35), ink, 0.97)
				if j % 3 == 0:
					ink.g = minf(1, light + 0.24)
					ink.b *= 2.2
					stroke(mid + Vector2(0, -2), a, length * 0.88, 0.10, ink, 0.92)
			# Lighter bristle ends break up the edge of each group.
			for j in 6:
				var end := tip + Vector2(rng.randf_range(-9, 6), rng.randf_range(-12, 6))
				var a := lerpf(angle, 1.57, rng.randf_range(0.06, 0.87))
				var light := clampf(value + rng.randf_range(-0.1, 0.36), 0.0, 1.0)
				stroke(end, a, rng.randf_range(9, 18), 0.16, Color(value, light, light * 0.28, 1), 0.96)
	clear_gutters()
	paint.generate_mipmaps()
	save_asset(ImageTexture.create_from_image(paint), "canopy_sprays")


# Leave transparent gutters between sprays for the filtered edges.
func clear_gutters():
	for i in [0, 253, 256, 509]:
		paint.fill_rect(Rect2i(i, 0, 3, SIZE), Color(0.38, 0.38, 0, 0))
		paint.fill_rect(Rect2i(0, i, SIZE, 3), Color(0.38, 0.38, 0, 0))


# Fold each painted fan over a curved spine. Three transverse rows give
# a raised shoulder and drooping tips at eight triangles per bough.
func bough(root: Vector3, angle: float, reach: float, breadth: float, drop: float, broadleaf := false):
	var ahead := radial(angle, 1, 0)
	var across := Vector3(-ahead.z, 0, ahead.x)
	var tile := Vector2(rng.randi_range(0, 1), rng.randi_range(0, 1))
	var hook := rng.randf_range(-0.27, 0.27) * reach
	var tilt := rng.randf_range(-0.25, 0.25)
	var tone := rng.randf_range(-0.14, 0.12)
	var start := vertices.size()
	for row in 3:
		var t := row * 0.5
		var center := root + ahead * (t * reach) + across * (hook * t * t)
		center.y += (0.13 * minf(1.0, reach) if row == 1 else 0.0) - drop * t
		if broadleaf and row == 1:
			center.y += 0.19 * breadth
		for lane in 3:
			var x := float(lane - 1)
			var p := center + across * x * breadth * (0.50 if row == 0 else 1.0)
			p.y += breadth * (tilt * x - 0.42 * absf(x))
			vertices.append(p)
			normals.append((Vector3.UP + across * x * 0.62 + ahead * (0.25 + 0.65 * t)).normalized())
			# UV.x selects the brush and controls tip flutter. UV.y holds the wash.
			var wash := 0.83 + tone - 0.22 * absf(x) - 0.32 * t
			if broadleaf:
				wash = 0.68 + tone + (0.21 if row == 1 else 0.0) - 0.15 * absf(x) - drop * 0.21
			uv.append(Vector2((4.0 if broadleaf else 2.0) + t, clampf(wash, 0.0, 1.0)))
			wrap.append((tile + Vector2(0.5 * lane, t)) * 0.5)
			if row > 0 and lane > 0:
				var m := start + row * 3 + lane
				indices.append_array(PackedInt32Array([m - 4, m - 1, m, m - 4, m, m - 3]))


func spire():
	trunk([Vector3.DOWN * 0.26, Vector3.ZERO, Vector3(-0.02, 0.27, 0.009),
			Vector3(-0.06, 0.53, 0.03), Vector3(-0.093, 1.12, 0.085), Vector3(-0.064, 1.82, 0.11),
			Vector3(0.037, 2.54, 0.024), Vector3(0, 3.31, -0.07), Vector3(0.13, 4.6, 0.04),
			Vector3(-0.09, 6.1, -0.027), Vector3(0, 7.42, 0)],
		[0.26, 0.237, 0.201, 0.172, 0.162, 0.146, 0.134, 0.145, 0.129, 0.11, 0.069],
		[Vector3(0.69, 1.49, 0.22), Vector3(2.15, 0.98, -0.17),
			Vector3(3.24, 1.16, 0.21), Vector3(4.73, 1.36, -0.21)])
	for i in 7:
		var y := 3.31 + i * 0.71
		var reach := 2.16 - i * 0.235
		var anchor := Vector3(0.14 * sin(float(i)), y, -0.07 * cos(i * 1.62))
		# A narrow core supports the sprays under the painted outer edge.
		tuft(anchor, Vector3(reach * 0.43, 0.61, reach * 0.38), 8, true)
		var count := 7 if i < 4 else 6
		for j in count:
			var a := i * 2.28 + (j + rng.randf_range(-0.28, 0.28)) * TAU / count
			var length := reach * rng.randf_range(0.72, 1.15)
			var start := anchor + Vector3.UP * rng.randf_range(-0.25, 0.25)
			var fall := rng.randf_range(0.56, 1.09) * (1.0 - i * 0.046)
			bough(start, a, length, reach * rng.randf_range(0.46, 0.70), fall)
	# The last shoots hang at uneven heights from a leaning leader.
	var top := Vector3(0.13, 7.83, -0.07)
	tuft(top, Vector3(0.25, 0.33, 0.21), 8, true)
	for i in 6:
		bough(top + Vector3.UP * 0.25, 2.4 * i, rng.randf_range(0.36, 0.59), 0.31, rng.randf_range(0.22, 0.64))
	var leader := top + Vector3(0.05, 0.68, -0.06)
	for i in 5:
		var start := leader.lerp(top, 0.11 * i)
		bough(start, 2.4 * i, 0.21 + 0.061 * i, 0.19 + 0.021 * i, 0.62 - 0.043 * i)


func forked():
	# A tall, uneven Y. Side limbs switch direction to leave a window
	# between the two leaders and clear intervals along the trunk.
	var split := Vector3(-0.18, 2.11, 0.13)
	var shoulder := Vector3(0.55, 3.44, -0.27)
	var bend := Vector3(0.41, 4.66, -0.45)
	var high := Vector3(1.02, 5.54, -0.42)
	var top := Vector3(0.69, 6.44, -0.12)
	trunk([Vector3.DOWN * 0.23, Vector3.ZERO, Vector3(0.019, 0.24, -0.025),
			Vector3(0.038, 0.59, -0.052), Vector3(0.01, 0.95, 0.02), Vector3(-0.04, 1.27, 0.07),
			Vector3(-0.174, 1.85, 0.109), split, Vector3(0.33, 2.79, 0.07), shoulder, bend, high, top],
		[0.29, 0.258, 0.232, 0.183, 0.164, 0.155, 0.164, 0.188, 0.133, 0.103, 0.092, 0.067, 0.034],
		[Vector3(-0.44, 1.26, 0.21), Vector3(0.85, 1.63, -0.28), Vector3(2.12, 1.11, -0.29),
			Vector3(3.13, 1.38, 0.28), Vector3(4.75, 0.94, -0.18)])
	leaf_cluster(top, 1.75, 1.05)
	twig(high, Vector3(1.79, 5.76, 0.12), 0.73)
	twig(high, Vector3(0.65, 5.79, -1.34), 0.91)
	twig(bend, Vector3(-0.38, 5.17, -1.28), 0.55)

	var lower := Vector3(-0.87, 3.11, 0.51)
	var knee := Vector3(-1.17, 4.17, 0.17)
	var crown := Vector3(-1.47, 4.93, 0.42)
	branch([split, Vector3(-0.61, 2.56, 0.47), lower, Vector3(-1.14, 3.52, 0.57),
			knee, crown], 0.113, 0.034)
	leaf_cluster(crown, 2.86, 1.06)
	twig(knee, Vector3(-1.72, 4.46, -0.79), 0.74)
	twig(lower, Vector3(-0.94, 3.84, 1.68), 0.81)

	var out := Vector3(1.43, 3.81, 0.32)
	var end := Vector3(1.88, 4.28, 0.16)
	branch([shoulder, Vector3(0.86, 3.69, 0.19), out, end], 0.091, 0.031)
	leaf_cluster(end, 0.14, 0.84)
	twig(out, Vector3(1.28, 4.08, 1.22), 0.63)
	twig(shoulder, Vector3(0.82, 3.45, -1.54), 0.68)
	twig(crown, Vector3(-0.93, 5.26, 1.02), 0.58)
	twig(top, Vector3(-0.21, 6.28, 0.71), 0.55)


func tuft(center: Vector3, size: Vector3, sides: int, tapered := false):
	var peak := vertices.size()
	vertices.append(center + Vector3.UP * size.y)
	normals.append(Vector3.UP)
	uv.append(Vector2(0.0, 1.0))
	var origin := Vector2(center.x, center.z)
	wrap.append(origin)
	var offset := rng.randf() * TAU
	# The small outer sprays and tapered boughs read from their rims.
	# Omit the inner ring to keep the crown batches light at board scale.
	var inner := 1 if tapered or sides <= 9 else 0
	for ring in range(inner, 3):
		var radius: float = [0.54, 0.89, 1.08][ring]
		var y: float = [0.78, 0.37, -0.22][ring]
		if tapered:
			radius = [0.24, 0.62, 1.12][ring]
			y = [0.66, 0.22, -0.37][ring]
		var start := vertices.size()
		for k in sides:
			var a := offset + TAU * (k + 0.18 * ring) / sides
			var r := radius * rng.randf_range(0.76, 1.24)
			var d := Vector3(r * cos(a), y + rng.randf_range(-0.15, 0.15), r * sin(a))
			vertices.append(center + d * size)
			normals.append(Vector3(d.x, maxf(0.08, y), d.z).normalized())
			uv.append(Vector2(radius, clampf(d.y * 0.76 + 0.24, 0.0, 1.0)))
			# Unroll the sides so strokes stay short along the rim.
			var arc: float = [0.61, 1.12, 1.74][ring]
			wrap.append(origin + Vector2(cos(a) * size.x, sin(a) * size.z) * arc)
			var m := start + k
			var n := start + (k + 1) % sides
			if ring == inner:
				indices.append_array(PackedInt32Array([peak, m, n]))
			else:
				indices.append_array(PackedInt32Array([m - sides, m, n, m - sides, n, n - sides]))
