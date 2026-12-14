import bpy
import math
import os


SEGMENTS = 32
RINGS = 59
BALL_RADIUS = 0.5
PATTERN_CURVE_RADIANS = 0.24
OUTPUT_BLEND = os.path.abspath(
    os.path.join(os.path.dirname(__file__), "..", "Assets", "Interaction", "Art", "ShibbiBeachBall", "ShibbiBeachBall.blend")
)
GROUND_REFERENCE = os.path.abspath(r"C:\Users\camar\Downloads\internal_ground_ao_texture.jpeg")


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)


def make_ball_material(name, color):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    material.diffuse_color = (*color, 1.0)
    bsdf = material.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.46
    bsdf.inputs["Metallic"].default_value = 0.0
    if "IOR" in bsdf.inputs:
        bsdf.inputs["IOR"].default_value = 1.46
    if "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = 0.08
    return material


def assign_sector_materials(obj):
    materials = [
        make_ball_material("BeachBall_White", (0.98, 0.98, 0.95)),
        make_ball_material("BeachBall_Blue", (0.025, 0.25, 0.82)),
        make_ball_material("BeachBall_Yellow", (1.0, 0.68, 0.02)),
        make_ball_material("BeachBall_Red", (0.90, 0.045, 0.035)),
    ]
    for material in materials:
        obj.data.materials.append(material)

    for polygon in obj.data.polygons:
        center = polygon.center.normalized()
        latitude = math.acos(max(-1.0, min(1.0, center.z)))
        longitude = math.atan2(center.y, center.x) % (2.0 * math.pi)
        curved_longitude = (longitude + PATTERN_CURVE_RADIANS * math.sin(latitude * 2.0)) % (2.0 * math.pi)
        polygon.material_index = min(3, int((curved_longitude / (2.0 * math.pi)) * 4.0))


def make_ground_reference():
    if not os.path.isfile(GROUND_REFERENCE):
        return
    bpy.ops.mesh.primitive_plane_add(size=4.0, location=(0.0, 0.0, -0.56))
    ground = bpy.context.object
    ground.name = "GroundReference_NotForUnityPrefab"
    ground["reference_image"] = GROUND_REFERENCE
    material = bpy.data.materials.new("GroundReference_SoftShadow")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    image_node = nodes.new("ShaderNodeTexImage")
    image_node.name = "ProvidedGroundAOReference"
    image_node.image = bpy.data.images.load(GROUND_REFERENCE, check_existing=True)
    links.new(image_node.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.72
    ground.data.materials.append(material)


def build():
    clear_scene()
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=SEGMENTS,
        ring_count=RINGS,
        radius=BALL_RADIUS,
        location=(0.0, 0.0, 0.0),
    )
    ball = bpy.context.object
    ball.name = "ShibbiBeachBall_Source"
    ball.data.name = "ShibbiBeachBall_SourceMesh_32x59"
    ball["segments"] = SEGMENTS
    ball["rings"] = RINGS
    ball["single_render_mesh"] = True
    ball["visual_diameter"] = 9.0
    ball["unity_prefab_collider_radius"] = 4.74
    bpy.ops.object.shade_smooth()
    assign_sector_materials(ball)
    make_ground_reference()
    bpy.context.view_layer.objects.active = ball
    ball.select_set(True)
    os.makedirs(os.path.dirname(OUTPUT_BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=OUTPUT_BLEND)
    print("Built Shibbi beach ball source:", OUTPUT_BLEND)
    print("Vertices:", len(ball.data.vertices), "Polygons:", len(ball.data.polygons))


if __name__ == "__main__":
    build()
