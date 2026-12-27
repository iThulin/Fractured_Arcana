extends SceneTree
## Run the Mono game with --fixed-fps 30 --script tools/verify_canopy.gd.
## Uses a real camera and the texture rendered by the woodland MultiMeshes.

var failures := 0
var camera: Camera3D
var mask: ImageTexture


func _initialize():
	run.call_deferred()


func check(ok: bool, message: String):
	if not ok:
		push_error(message)
		failures += 1


func frames(count: int):
	for i in count:
		await process_frame


func opening(point: Vector3) -> float:
	var uv := camera.unproject_position(point) / root.get_visible_rect().size
	if not Rect2(0, 0, 1, 1).has_point(uv):
		push_error("Test point left the view")
		failures += 1
		return 0.0
	return mask.get_image().get_pixelv(Vector2i(uv * mask.get_size())).r


func run():
	root.physics_object_picking = false
	var field := preload("res://Scenes/Combat/Battlefield.tscn").instantiate()
	for child in field.get_children():
		if child.name not in ["HexGridManager", "GroundMesh", "DirectionalLight3D", "CameraController", "WorldEnvironment"]:
			child.free()
	var grid = field.get_node("HexGridManager")
	grid.Theme = 1
	grid.GridWidth = 14
	grid.GridHeight = 12
	grid.MapSeed = 425 # a forest with no leyline, so no tile starts with an element
	root.add_child(field)
	await frames(20)
	field.get_node("CameraController").set_process(false)
	camera = root.get_camera_3d()
	var manager = grid.get_node("CanopyOcclusionManager")
	var crowns := get_nodes_in_group("canopy_props")
	check(crowns.size() == 3, "Default crown batches")
	if crowns.is_empty():
		quit(1)
		return
	var material: ShaderMaterial = crowns[0].material_override
	mask = material.get_shader_parameter("opening_mask")
	if not mask:
		push_error("Missing opening texture")
		quit(1)
		return
	var first: Transform3D = crowns[0].multimesh.get_instance_transform(0)
	for parameter in ["pine_sprays", "broadleaf_fans"]:
		var texture: Texture2D = material.get_shader_parameter(parameter)
		check(texture != null, "Missing " + parameter)
		if texture:
			var atlas := texture.get_image()
			check(atlas.has_mipmaps(), "Missing mipmaps on " + parameter)
			for tile in 4:
				var origin := Vector2i(tile % 2, tile / 2) * 256
				check(atlas.get_pixelv(origin).a < 0.05, "Opaque gutter on " + parameter)
				check(atlas.get_pixelv(origin + Vector2i(128, 128)).a > 0.5, "Empty brush on " + parameter)
	var bark: Texture2D = material.get_shader_parameter("bark_marks")
	check(bark != null and bark.get_image().has_mipmaps(), "Missing filtered bark")
	var ground: ImageTexture = material.get_shader_parameter("root_ground")
	var rect: Vector4 = material.get_shader_parameter("root_ground_rect")
	check(ground != null and rect.z > 0.0 and rect.w > 0.0, "Missing root heights")
	if ground and rect.z > 0.0 and rect.w > 0.0:
		var image := ground.get_image()
		check(image.get_format() == Image.FORMAT_RGH, "Root ground channels")
		var corner := Vector2(rect.x, rect.y)
		var step := Vector2(rect.z, rect.w) / Vector2(image.get_size())
		for c in crowns:
			for i in c.multimesh.instance_count:
				var origin: Vector3 = c.multimesh.get_instance_transform(i).origin
				var point := (Vector2(origin.x, origin.z) - corner) / step
				if not Rect2(Vector2.ZERO, Vector2(image.get_size())).grow(-1.0).has_point(point):
					check(false, "Trunk beyond height texture")
					continue
				# The vertex shader samples linearly between texel centres.
				var q := point - Vector2(0.5, 0.5)
				var cell := Vector2i(q.floor())
				var frac := q - Vector2(cell)
				var a := image.get_pixelv(cell).lerp(image.get_pixelv(cell + Vector2i.RIGHT), frac.x)
				var b := image.get_pixelv(cell + Vector2i.DOWN).lerp(image.get_pixelv(cell + Vector2i.ONE), frac.x)
				var sample := a.lerp(b, frac.y)
				check(sample.g > 0.9, "Missing contact wash at trunk")
				check(absf(sample.r - origin.y) < 0.30, "Root height disagrees with scatter")
	var heights := PackedFloat32Array()
	for c in crowns:
		check(c.material_override == material, "Unshared opening mask")
		var bounds: AABB = c.multimesh.mesh.get_aabb()
		check(bounds.position.y <= 0.0, "Default tree floats above its pivot")
		heights.append(bounds.end.y)
		var arrays: Array = c.multimesh.mesh.surface_get_arrays(0)
		var wood := 0
		var tips := 0
		var tip_x := 3.0 if bounds.end.y > 8.0 else 5.0
		var flare := 0.0
		var trunk := 0.0
		var raised := false
		var buried := false
		var positions: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
		var uv: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV]
		for i in uv.size():
			var coord := uv[i]
			if coord.x < 0.0:
				wood += 1
				var p := positions[i]
				var radius := Vector2(p.x, p.z).length()
				if coord.x == -2.0:
					raised = raised or (radius > 0.58 and p.y > 0.025)
					buried = buried or (radius > 1.0 and p.y < -0.03)
				elif coord.x == -3.0:
					flare = maxf(flare, radius) if absf(p.y) < 0.15 else flare
					trunk = maxf(trunk, p.y)
			elif is_equal_approx(coord.x, tip_x):
				tips += 1
		check(flare > 0.25 and trunk > 3.5, "Missing flared trunk")
		check(raised and buried, "Roots must spread above ground and bury their ends")
		check(wood > 0 and tips > 0 and arrays[Mesh.ARRAY_TEX_UV2] != null, "Missing branches or painted tips")
	heights.sort()
	if heights.size() == 3:
		check(heights[1] - heights[0] > 1.5 and heights[2] - heights[1] > 1.5, "Crown heights too similar")
		check(is_equal_approx(material.get_shader_parameter("model_height"), heights[2]), "Tallest crown must set the wind height")
	# The forest's recipe sets the board's shape, so the tile nearest its middle is looked up.
	var middle: Vector3 = (grid.GridBoundsMin + grid.GridBoundsMax) * 0.5
	var coord := Vector2i.ZERO
	var tile = null
	for q in range(-40, 41):
		for r in range(-40, 41):
			var near = grid.GetTileView(Vector2i(q, r))
			if near and (not tile or near.global_position.distance_to(middle) < tile.global_position.distance_to(middle)):
				tile = near
				coord = Vector2i(q, r)
	var center: Vector3 = tile.global_position
	camera.global_position = center + Vector3(0, 17, 22)
	camera.look_at(center)
	await frames(16)
	check(opening(center) < 0.01, "Empty clearing")
	var actors := []
	for i in 18:
		var actor := Node3D.new()
		grid.add_child(actor)
		actor.add_to_group("units")
		actor.global_position = center + Vector3.LEFT * 7.0
		actors.append(actor)
	var last = actors.back()
	last.global_position = center + Vector3.RIGHT * 7.0
	await frames(2)
	check(opening(last.global_position) > 0.99, "Actor beyond the former array limit")
	camera.global_position = center + Vector3(17, 16, 8)
	camera.look_at(center)
	await frames(2)
	check(opening(last.global_position) > 0.99, "Camera rotation")
	last.global_position = center
	await frames(2)
	check(opening(center) > 0.99, "Moving actor")
	for actor in actors:
		actor.hide()
	await frames(4)
	check(opening(center) > 0.1 and opening(center) < 0.95, "Gradual recovery")
	await frames(16)
	check(opening(center) < 0.01, "Hidden actor leaves no opening")
	last.remove_from_group("units")
	last.add_to_group("canopy_focus")
	last.show()
	await frames(2)
	check(opening(center) > 0.99, "Authored focus")
	last.queue_free()
	await frames(18)
	check(opening(center) < 0.01, "Removed focus")
	tile.SetTargetHighlight(true)
	await frames(2)
	check(opening(center) > 0.99, "Targeted tile")
	tile.SetTargetHighlight(false)
	await frames(18)
	check(opening(center) < 0.01, "Cleared target")
	tile.SetDeploymentHighlight(true)
	await frames(2)
	check(opening(center) > 0.99, "Deployment highlight")
	tile.SetDeploymentHighlight(false)
	# Holding Alt draws the element marks. Arcane has no mark, but the trees still open over it.
	var zone: Node3D = load("res://Scripts/Systems/Combat/Core/MovementZoneRenderer.cs").new()
	field.add_child(zone)
	check(not zone.HasElementsToShow(grid), "Alt hint without elements")
	grid.MapEventImbuePatch(coord, 0, 5)
	check(zone.HasElementsToShow(grid), "Alt hint for arcane ground on a map with trees")
	await frames(18)
	check(opening(center) < 0.01, "Element without Alt")
	zone.RefreshGroundMarks(grid)
	await frames(2)
	check(opening(center) > 0.99, "Element while Alt is held")
	zone.ClearGroundMarks()
	await frames(18)
	check(opening(center) < 0.01, "Element after Alt")
	grid.EnableCanopyProps = false
	grid.SpawnCanopyProps()
	await frames(3)
	check(get_nodes_in_group("canopy_props").is_empty(), "Disabled canopy still rendered")
	check(not manager.is_processing(), "Disabled feeder")
	check(not zone.HasElementsToShow(grid), "Alt hint for arcane ground without trees")
	grid.MapEventImbuePatch(coord, 1, 1)
	check(zone.HasElementsToShow(grid), "Alt hint for fire without trees")
	zone.free()
	check(ground != null and ground.get_width() == 1 and ground.get_image().get_pixel(0, 0).g == 0.0,
		"Contact wash survived canopy removal")
	grid.EnableCanopyProps = true
	grid.SpawnCanopyProps()
	await frames(3)
	crowns = get_nodes_in_group("canopy_props")
	check(crowns.size() == 3 and crowns[0].multimesh.get_instance_transform(0) == first, "Repeatable scatter")
	check(manager.is_processing() and opening(center) < 0.01, "Clean rebuild")
	check(ground != null and ground.get_width() > 1 and material.get_shader_parameter("root_ground") == ground,
		"Rebuilt roots lost the shared ground texture")
	for child in grid.get_children():
		if child.has_node("HexMesh") or child.is_in_group("generated_obstacle") or child.is_in_group("generated_prop"):
			child.queue_free()
	grid.MapRecipeId = "grand_hall"
	grid.GenerateMap()
	await frames(4)
	check(get_nodes_in_group("canopy_props").is_empty() and not manager.is_processing(), "Indoor reset")
	# Let the rebuilt scene finish its queued render work before teardown.
	await frames(35)
	root.remove_child(field)
	field.free()
	await frames(4)
	print("Canopy checks finished with ", failures, " failures.")
	quit(int(failures > 0))
