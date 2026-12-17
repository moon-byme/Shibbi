import bpy
import os


SOURCE_OBJECT = "Sphere"
OUTPUT_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "Assets", "Interaction", "Art", "ShibbiBeachBall"))
TEXTURE_PATH = os.path.join(OUTPUT_ROOT, "beach_ball_base_color.png")
GLB_PATH = os.path.join(OUTPUT_ROOT, "beach_ball.glb")
IMAGE_SIZE = 1024


def ensure_output_root():
    os.makedirs(OUTPUT_ROOT, exist_ok=True)


def configure_bake_image():
    image = bpy.data.images.get("BeachBallBaseColor")
    if image is None:
        image = bpy.data.images.new("BeachBallBaseColor", width=IMAGE_SIZE, height=IMAGE_SIZE)
    else:
        image.scale(IMAGE_SIZE, IMAGE_SIZE)

    image.generated_color = (0.8, 0.8, 0.8, 1.0)
    image.filepath_raw = TEXTURE_PATH
    image.file_format = "PNG"
    return image


def bake_material_color(obj, image):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)

    for material in obj.data.materials:
        if material is None or not material.use_nodes:
            continue
        nodes = material.node_tree.nodes
        image_node = nodes.get("BeachBallBakeTarget")
        if image_node is None:
            image_node = nodes.new("ShaderNodeTexImage")
            image_node.name = "BeachBallBakeTarget"
        image_node.image = image
        nodes.active = image_node

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = IMAGE_SIZE
    scene.render.resolution_y = IMAGE_SIZE
    scene.render.resolution_percentage = 100

    # Diffuse color baking is supported by Cycles and captures the procedural
    # color pattern without carrying Blender-only shader nodes into Unity.
    scene.render.engine = "BLENDER_EEVEE"
    try:
        scene.render.engine = "CYCLES"
        scene.cycles.samples = 16
        scene.cycles.use_denoising = True
        bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, margin=8, use_clear=True)
    finally:
        scene.render.engine = "BLENDER_EEVEE"

    image.save_render(TEXTURE_PATH)


def assign_baked_material(obj, image):
    material = bpy.data.materials.get("BeachBallBaked") or bpy.data.materials.new("BeachBallBaked")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    nodes.clear()

    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = image
    shader.inputs["Roughness"].default_value = 0.42
    shader.inputs["Specular IOR Level"].default_value = 0.28
    links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])

    obj.data.materials.clear()
    obj.data.materials.append(material)
    for polygon in obj.data.polygons:
        polygon.material_index = 0


def export_glb(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.gltf(
        filepath=GLB_PATH,
        export_format="GLB",
        use_selection=True,
        export_apply=True,
        export_materials="EXPORT",
        export_image_format="AUTO",
        export_texcoords=True,
        export_normals=True,
    )


def main():
    ensure_output_root()
    obj = bpy.data.objects.get(SOURCE_OBJECT)
    if obj is None or obj.type != "MESH":
        raise RuntimeError(f"Expected mesh object '{SOURCE_OBJECT}'.")

    image = configure_bake_image()
    bake_material_color(obj, image)
    assign_baked_material(obj, image)
    export_glb(obj)
    print(f"Exported {GLB_PATH}")
    print(f"Baked {TEXTURE_PATH}")


if __name__ == "__main__":
    main()
