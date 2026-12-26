extends SceneTree
## Use the Mono executable with a renderer after building the game.
## godot --audio-driver Dummy --script tools/verify_terrain_paint.gd

const BATTLEFIELD := preload("res://Scenes/Combat/Battlefield.tscn")
const PAINT := preload("res://Assets/Terrain/terrain_paint.res")
var failures := 0
var grid


func _initialize():
	run.call_deferred()


func check(condition: bool, label: String):
	if not condition:
		failures += 1
		push_error(label)


func ground() -> ShaderMaterial:
	var tile = grid.GetTileView(Vector2i.ZERO)
	if not tile:
		return null
	return tile.get_node("HexMesh").get_active_material(0) as ShaderMaterial


func verify_boulders(material: ShaderMaterial):
	var mask := material.get_shader_parameter("rock_contacts") as Texture2D
	check(mask != null and mask.get_width() > 1, "Missing boulder footprint texture")
	if not mask:
		return
	var image := mask.get_image()
	var corner: Vector2 = material.get_shader_parameter("rock_contact_corner")
	var span: float = material.get_shader_parameter("rock_contact_span")
	var count := 0
	for prop in get_nodes_in_group("rock_props"):
		if prop.material_override != grid.MountainRockMaterial:
			continue
		var rocks: MultiMesh = prop.multimesh
		for i in rocks.instance_count:
			var p := rocks.get_instance_transform(i).origin
			var uv := (Vector2(p.x, p.z) - corner) / span
			var pixel := Vector2i(uv * Vector2(image.get_size()))
			check(Rect2i(Vector2i.ZERO, image.get_size()).has_point(pixel) and image.get_pixelv(pixel).r > 0.6,
				"Footprint missed its boulder")
			count += 1
	check(count > 0, "No mountain boulders in test map")
	grid.EnableRockProps = false
	grid.SpawnRockProps()
	check(mask.get_width() == 1 and mask.get_image().get_pixel(0, 0).r == 0, "Stale contact shade")
	grid.EnableRockProps = true
	grid.SpawnRockProps()
	check(mask.get_image().get_data() == image.get_data(), "Rebuilt scatter changed the mask")


func run():
	var field := BATTLEFIELD.instantiate()
	for child in field.get_children():
		if child.name not in ["HexGridManager", "GroundMesh", "DirectionalLight3D", "CameraController", "WorldEnvironment"]:
			child.free()
	grid = field.get_node("HexGridManager")
	grid.Theme = 4 # Mountain
	grid.MapSeed = 422
	grid.GridWidth = 14
	grid.GridHeight = 12
	root.add_child(field)
	for i in 8:
		await process_frame

	var stone := ground()
	check(stone != null, "Missing splat material")
	if not stone:
		quit(1)
		return
	check(PAINT.get_image().has_mipmaps(), "Missing paint mipmaps")
	for material in [stone, grid.RockMaterial, grid.MountainRockMaterial]:
		check(material.get_shader_parameter("terrain_paint") == PAINT, "Unshared paint texture")
	verify_boulders(stone)
	var relief = grid.StoneNoiseAmp
	for recipe in ["grand_hall", "highland_crags"]:
		# Match CharacterStagingPreview.ClearGridChildren before regenerating.
		for child in grid.get_children():
			if child.has_node("HexMesh") or child.is_in_group("generated_obstacle") or child.is_in_group("generated_prop"):
				child.queue_free()
		grid.MapRecipeId = recipe
		grid.GenerateMap()
		for i in 4:
			await process_frame
		var surface := ground()
		check(surface != null, "Missing ground in " + recipe)
		if surface:
			var outdoors: bool = recipe == "highland_crags"
			check(surface.get_shader_parameter("use_terrain_paint") == outdoors, "Wrong paint on " + recipe)
			check((surface.get_shader_parameter("rock_contacts") != null) == outdoors, "Wrong mask on " + recipe)
	check(grid.StoneNoiseAmp == relief, "Outdoor relief did not return")
	print("Terrain checks finished with ", failures, " failures.")
	quit(int(failures > 0))
