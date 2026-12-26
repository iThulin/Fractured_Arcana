extends SceneTree
## Run once with Godot --headless --script tools/bake_terrain_paint.gd.
## Linear data, including alpha. The palette lives in the materials.

const SIZE := 1024
const GRID := Vector2i(8, 15)
const OUTPUT := "res://Assets/Terrain/terrain_paint.res"
var rng := RandomNumberGenerator.new()
var sites: Array[Vector3] = []
var field := PackedFloat32Array()


func _initialize() -> void:
	rng.seed = 158948
	for i in GRID.x * GRID.y:
		sites.append(Vector3(rng.randf_range(0.1, 0.9), rng.randf_range(0.1, 0.9), rng.randf()))
	for i in 256 * 256:
		field.append(rng.randf())

	var strokes := PackedFloat32Array()
	strokes.resize(SIZE * SIZE)
	strokes.fill(0.5)
	paint(strokes, 2100, 40.0, 0.86)
	paint(strokes, 6200, 18.0, 0.71)
	paint(strokes, 13000, 7.0, 0.58)
	var flecks := PackedFloat32Array()
	flecks.resize(SIZE * SIZE)
	paint(flecks, 4800, 6.0, 1.0)

	var img := Image.create_empty(SIZE, SIZE, false, Image.FORMAT_RGBA8)
	for y in SIZE:
		for x in SIZE:
			var idx := y * SIZE + x
			var uv := Vector2(x, y) / SIZE
			var rock := bedrock(uv, strokes[idx], flecks[idx])
			img.set_pixel(x, y, Color(rock.x, rock.y, strokes[idx], flecks[idx]))
	img.generate_mipmaps()
	var tex := ImageTexture.create_from_image(img)
	var err := ResourceSaver.save(tex, OUTPUT, ResourceSaver.FLAG_COMPRESS)
	if err != OK:
		push_error(error_string(err))
		quit(1)
		return
	var saved := ResourceLoader.load(OUTPUT, "Texture2D", ResourceLoader.CACHE_MODE_IGNORE) as Texture2D
	if not saved or saved.get_image().get_data() != img.get_data():
		push_error("Baked channels or mip levels did not survive the round trip.")
		quit(1)
		return
	print("Verified terrain paint ", img.get_size(), ", ", img.get_mipmap_count(), " mip levels.")
	quit()


# Each stroke has a sloping chisel end, a taper and uneven bristle lengths.
func paint(layer: PackedFloat32Array, count: int, scale: float, opacity: float) -> void:
	for i in count:
		var x := rng.randi_range(0, SIZE - 1)
		var y := rng.randi_range(0, SIZE - 1)
		var angle := rng.randf_range(-0.48, 0.48) + sin(x * TAU * 3 / SIZE) * 0.24
		var along := Vector2.from_angle(angle)
		var across := Vector2(-along.y, along.x)
		var length_px := scale * rng.randf_range(0.45, 1.45)
		var width := length_px * rng.randf_range(0.13, 0.41)
		var pigment := rng.randf_range(0.45, 1.0) if opacity == 1.0 else rng.randf()
		var dx := ceili(length_px + width)
		var dy := ceili(absf(along.y) * length_px + width)
		for j in range(-dy, dy + 1):
			for k in range(-dx, dx + 1):
				var p := Vector2(k, j)
				var v := p.dot(across) / width
				if absf(v) > 1.0:
					continue
				var u := p.dot(along) / length_px
				var bristle := field[(int(v * width) + x + i) & 65535]
				var rim := maxf(absf(u + 0.12 * v) + v * v * 0.34, absf(v) + u * 0.18)
				var mask := 1.0 - smoothstep(0.76, 1.0, rim + (bristle - 0.5) * 0.39)
				var pos := posmod(y + j, SIZE) * SIZE + posmod(x + k, SIZE)
				layer[pos] = lerpf(layer[pos], pigment, mask * opacity * (0.65 + bristle * 0.35))


# Bilinear noise on a torus. All frequencies must divide 256.
func wash(uv: Vector2, freq: int) -> float:
	var p := uv * freq
	var x := floori(p.x)
	var y := floori(p.y)
	var f := p - p.floor()
	var i := posmod(x, freq)
	var j := posmod(x + 1, freq)
	var a := posmod(y, freq) * 256
	var b := posmod(y + 1, freq) * 256
	return lerpf(lerpf(field[a + i], field[a + j], f.x), lerpf(field[b + i], field[b + j], f.x), f.y)


# Compress and fracture the strata. Lose parts of the contour in the wash,
# leaving narrow chalk catches on just one side of the remaining fissures.
func bedrock(uv: Vector2, stroke: float, fleck: float) -> Vector2:
	var wide := wash(uv, 8)
	var middle := wash(uv, 32)
	var grit := wash(uv, 128)
	var point := uv * Vector2(GRID) + Vector2(wide, wash(uv + Vector2(0.3, 0.2), 8)) * 0.62
	point += Vector2(middle - 0.5, grit - 0.5) * 0.09
	point.y += (middle - 0.5) * 0.29 + (stroke - 0.5) * 0.056
	var first := 10.0
	var second := 10.0
	var value := 0.0
	var offset := Vector2.ZERO
	var origin := Vector2i(point.floor())
	for j in range(origin.y - 1, origin.y + 2):
		for i in range(origin.x - 1, origin.x + 2):
			var site := sites[posmod(j, GRID.y) * GRID.x + posmod(i, GRID.x)]
			var delta := point - Vector2(i + site.x, j + site.y)
			var d := delta.length_squared()
			if d < first:
				second = first
				first = d
				offset = delta
				value = site.z
			elif d < second:
				second = d
	var gap := sqrt(second) - sqrt(first)
	var edge := 1.0 - smoothstep(0.012, 0.062, gap)
	var lip := 1.0 - smoothstep(0.03, 0.15, gap)
	var light := smoothstep(-0.18, 0.1, offset.dot(Vector2(-0.46, 0.89)))
	var exposed := smoothstep(0.27, 0.64, middle * 0.52 + stroke * 0.3 + grit * 0.18)
	var plane := 0.51 + (value - 0.5) * 0.32 + offset.y * 0.09
	plane += exposed * (lip * (light * 0.45 - 0.16) - edge * 0.54)
	var growth := wide * 0.35 + (1.0 - middle) * 0.27 + grit * 0.16 + stroke * 0.22
	growth += lip * 0.092 + fleck * 0.13
	return Vector2(clampf(plane, 0.0, 1.0), smoothstep(0.65, 0.74, growth))
