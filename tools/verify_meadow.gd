extends SceneTree

# Run from the project with the Mono editor executable after building C#.
# godot --fixed-fps 30 --audio-driver Dummy --script tools/verify_meadow.gd
# For actual frame times, omit fixed FPS. Add --large after --benchmark for 25x25.
# godot --audio-driver Dummy --script tools/verify_meadow.gd -- --benchmark
# A real renderer is required to read the texture seen by the grass material.
const PRESENTER = preload("res://Scripts/Systems/Combat/Presentation/CombatPresenter.cs")
const BATTLEFIELD = preload("res://Scenes/Combat/Battlefield.tscn")
enum Movement { WALKED, FORCED, TELEPORT }

var grass: ShaderMaterial
var failures := 0

func _initialize():
    run.call_deferred()

func frames(count: int):
    for i in count:
        await process_frame

func check(label: String, ok: bool):
    if not ok:
        failures += 1
        push_error("Meadow check failed for " + label)

func sample(world: Vector3) -> Color:
    var tex: Texture2D = grass.get_shader_parameter("track_field")
    var corner: Vector2 = grass.get_shader_parameter("track_corner")
    var extent: float = grass.get_shader_parameter("track_extent")
    var uv := (Vector2(world.x, world.z) - corner) / extent
    return tex.get_image().get_pixelv(Vector2i(uv * tex.get_width()))

func measure(label: String, walker: Node3D = null):
    const COUNT := 180
    var intervals := PackedInt64Array()
    var origin := Vector3.ZERO
    if walker:
        origin = walker.global_position
    await frames(30)
    var start := Time.get_ticks_usec()
    var last := start
    for i in COUNT:
        if walker:
            # An animated body drives the same contact field as a presenter tween.
            walker.global_position = origin + Vector3.FORWARD * (2.68 * sin(TAU * i / 90.0))
        await process_frame
        var now := Time.get_ticks_usec()
        intervals.append(now - last)
        last = now
    if walker:
        walker.global_position = origin
    intervals.sort()
    var ms := (last - start) / (COUNT * 1000.0)
    var p95 := intervals[ceili(0.95 * COUNT) - 1] / 1000.0
    print("Meadow %s, %d frames, %.1f fps, %.2f ms mean, %.2f ms p95" % [
        label, COUNT, 1000.0 / ms, ms, p95])

func benchmark(battle: Node, grid: Node, unit: Node3D):
    print("Meadow ", grid.GridWidth, "x", grid.GridHeight, " seed ", grid.MapSeed,
        ", ", RenderingServer.get_current_rendering_method(), ", ", root.size,
        ", 3D scale ", root.scaling_3d_scale, ", 3D MSAA ", root.msaa_3d,
        ", 2D MSAA ", root.msaa_2d)
    await measure("deployment")
    await measure("moving", unit)
    var rig := battle.get_node("CameraController")
    rig.set_process(false)
    var cam := root.get_camera_3d()
    var center: Vector3 = (grid.GridBoundsMin + grid.GridBoundsMax) * 0.5
    var size: Vector3 = grid.GridBoundsMax - grid.GridBoundsMin
    var zoom := minf(rig.MaxZoom, maxf(size.x, size.z) * rig.MaxZoomSpanFactor)
    var lens := tan(deg_to_rad(37.5)) / tan(deg_to_rad(cam.fov * 0.5))
    cam.global_position = center + Vector3(-0.5, sqrt(0.5), 0.5) * zoom * lens
    cam.look_at(center)
    await measure("full zoom out")

func check_profiles(battle: Node, unit: Node3D):
    battle.get_node("CameraController").set_process(false)
    var cam := root.get_camera_3d()
    var closest: MultiMesh
    var best := INF
    for node in get_nodes_in_group("painterly_grass"):
        if node is MultiMeshInstance3D:
            var d: float = node.multimesh.custom_aabb.get_center().distance_to(unit.global_position)
            if d < best:
                closest = node.multimesh
                best = d
    if not closest:
        check("generated meadow", false)
        return
    var saved := cam.global_transform
    cam.global_position = unit.global_position + Vector3(0, 4, 6)
    await frames(10)
    var detail := closest.mesh.surface_get_arrays(0)
    var count := closest.instance_count
    cam.global_position += Vector3.UP * 45.0
    await frames(10)
    var overview := closest.mesh.surface_get_arrays(0)
    check("seven and four vertices per blade", detail[Mesh.ARRAY_VERTEX].size() == 70
        and overview[Mesh.ARRAY_VERTEX].size() == 40)
    check("same tufts", closest.instance_count == count)
    if detail[Mesh.ARRAY_VERTEX].size() == 70 and overview[Mesh.ARRAY_VERTEX].size() == 40:
        for i in 10:
            var a := i * 7 + 6
            var b := i * 4 + 3
            check("same foot and tip %d" % i, detail[Mesh.ARRAY_TEX_UV2][a] == overview[Mesh.ARRAY_TEX_UV2][b]
                and detail[Mesh.ARRAY_VERTEX][a] == overview[Mesh.ARRAY_VERTEX][b])
    cam.global_transform = saved
    await frames(10)

func run():
    if DisplayServer.get_name() == "headless":
        push_error("Use a graphics window to check the grass texture.")
        quit(1)
        return

    var battle = BATTLEFIELD.instantiate()
    var grid = battle.get_node("HexGridManager")
    grid.Theme = 0
    grid.MapSeed = 422
    var args := OS.get_cmdline_user_args()
    var large := "--benchmark" in args and "--large" in args
    grid.GridWidth = 25 if large else 14
    grid.GridHeight = 25 if large else 12
    var previous_msaa := root.msaa_2d
    root.add_child(battle)
    current_scene = battle
    await frames(20)
    grass = grid.PainterlyGrassMaterial
    var units := get_nodes_in_group("units")
    if units.size() < 2 or grass.get_shader_parameter("track_field") == null:
        push_error("Expected two deployed units and a live meadow.")
        quit(1)
        return

    var unit: Node3D = units[0]
    if "--benchmark" in args:
        await benchmark(battle, grid, unit)
        quit()
        return
    await check_profiles(battle, unit)
    var old := unit.global_position
    var start: Vector3 = grid.GetTileView(Vector2i(7, 3)).global_position
    var finish: Vector3 = grid.GetTileView(Vector2i(7, 4)).global_position
    var middle := start.lerp(finish, 0.5)
    check("stationary unit", sample(old).b > 0.95)
    check("another unit", sample(units[1].global_position).b > 0.95)
    var rest := sample(old.lerp(start, 0.5)).b # a rock or bush there presses the grass already
    unit.global_position = start
    await frames(3)
    check("old position", sample(old).b == 0)
    check("no path on placement", sample(old.lerp(start, 0.5)).b == rest)
    check("new footprint", sample(start).b > 0.95)
    var edge := sample(start + Vector3.RIGHT * 0.5)
    check("outward bend", edge.r * 2.0 - edge.b > 0.4)

    check("queue walk", PRESENTER.TryDeferMoveVisual(unit, finish, Movement.WALKED))
    await frames(8)
    check("walk arrival", unit.global_position.distance_to(finish) < 0.001)
    check("walk trail", sample(middle).b > 0.8)
    await frames(11)
    var pressure := sample(middle).b
    check("partial recovery", pressure > 0 and pressure < 0.8)
    await frames(19)
    check("full recovery", sample(middle).b == 0)

    check("queue push", PRESENTER.TryDeferMoveVisual(unit, start, Movement.FORCED))
    await frames(10)
    check("push trail", sample(middle).b > 0.75)
    await frames(35)
    check("queue teleport", PRESENTER.TryDeferMoveVisual(unit, finish, Movement.TELEPORT))
    await frames(4)
    check("no teleport trail", sample(middle).b == 0)
    unit.hide()
    await frames(3)
    check("hidden unit", sample(finish).b == 0)

    unit.show()
    unit.global_position = start
    await frames(2)
    unit.global_position += Vector3.RIGHT * 1.65
    await frames(2)
    check("trail before rebuild", sample(start).b > 0.8)
    grid.GrassLodEnabled = false
    grid.SpawnPainterlyGrass()
    await frames(4)
    check("rebuild clears trails", sample(start).b == 0)
    check("interaction without LOD", sample(unit.global_position).b > 0.95)
    grid.EnablePainterlyGrass = false
    grid.SpawnPainterlyGrass()
    await frames(3)
    check("disabled field", not grass.get_shader_parameter("use_tracks")
        and get_nodes_in_group("painterly_grass").is_empty())
    root.remove_child(battle)
    battle.free()
    check("canvas AA restored", root.msaa_2d == previous_msaa)
    print("Meadow checks finished with ", failures, " failures.")
    quit(int(failures > 0))
