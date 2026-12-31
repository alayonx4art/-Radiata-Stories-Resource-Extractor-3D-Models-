# Panel de animaciones para los modelos de Radiata Tools
# En la vista 3D: tecla N, pestaña "Radiata"
bl_info = {
    "name": "Panel de animaciones (Radiata Tools)",
    "author": "alayonx4",
    "version": (1, 0, 0),
    "blender": (3, 6, 0),
    "location": "Vista 3D > N > Radiata",
    "description": "Lista las animaciones del personaje y las reproduce con un clic",
    "category": "Animation",
}
import bpy


def esqueleto(ctx):
    """El esqueleto elegido, el de la malla elegida, o el primero que tenga animaciones"""
    o = getattr(ctx, "object", None) or ctx.view_layer.objects.active
    if o:
        if o.type == "ARMATURE":
            return o
        for m in o.modifiers:
            if m.type == "ARMATURE" and m.object:
                return m.object
        if o.parent and o.parent.type == "ARMATURE":
            return o.parent
    todos = [x for x in ctx.scene.objects if x.type == "ARMATURE"]
    con = [x for x in todos if x.animation_data and x.animation_data.nla_tracks]
    return (con or todos or [None])[0]


def suyas(arm):
    """Nombres de las acciones que Blender guardó para este esqueleto (vacío = no se sabe, mostrar todas)"""
    ad = arm.animation_data if arm else None
    if not ad:
        return set()
    return {s.action.name for t in ad.nla_tracks for s in t.strips if s.action}


def poner(ctx, arm, accion):
    ad = arm.animation_data or arm.animation_data_create()
    for t in ad.nla_tracks:
        t.mute = True
        t.is_solo = False
    for h in arm.pose.bones:   # que no quede nada de la animación anterior
        h.matrix_basis.identity()
    ad.action = accion
    # Blender 4.4 en adelante: cada acción tiene su "slot"
    if hasattr(ad, "action_slot") and ad.action_slot is None and len(accion.slots):
        ad.action_slot = accion.slots[0]
    # al importar, Blender dibuja los huesos como bolas que tapan al personaje: mejor líneas
    arm.data.show_bone_custom_shapes = False
    arm.data.display_type = "STICK"
    a, b = accion.frame_range
    ctx.scene.frame_start = int(round(a))
    ctx.scene.frame_end = max(int(round(a)) + 1, int(round(b)))
    ctx.scene.frame_set(int(round(a)))


def tocando(ctx):
    return bool(ctx.screen and ctx.screen.is_animation_playing)


def al_elegir(self, ctx):
    arm = esqueleto(ctx)
    i = self.radiata_indice
    if arm is None or not 0 <= i < len(bpy.data.actions):
        return
    poner(ctx, arm, bpy.data.actions[i])
    if not bpy.app.background and ctx.screen and not tocando(ctx):
        try:
            bpy.ops.screen.animation_play()
        except RuntimeError:
            pass


class RADIATA_UL_lista(bpy.types.UIList):
    def draw_item(self, ctx, layout, data, item, icon, active_data, active_prop, index=0, flt_flag=0):
        layout.label(text=item.name.split("_")[0])

    def filter_items(self, ctx, data, prop):
        ac = getattr(data, prop)
        s = suyas(esqueleto(ctx))
        q = ctx.scene.radiata_busca.strip().lower()
        ver = [self.bitflag_filter_item if (not s or a.name in s) and q in a.name.lower() else 0 for a in ac]
        return ver, []


class RADIATA_OT_mover(bpy.types.Operator):
    bl_idname = "radiata.mover"
    bl_label = "Otra animación"
    bl_description = "Pasa a la animación anterior o a la siguiente"
    paso: bpy.props.IntProperty(default=1)

    def execute(self, ctx):
        s = suyas(esqueleto(ctx))
        q = ctx.scene.radiata_busca.strip().lower()
        v = [i for i, a in enumerate(bpy.data.actions) if (not s or a.name in s) and q in a.name.lower()]
        if not v:
            return {"CANCELLED"}
        i = ctx.scene.radiata_indice
        k = v.index(i) + self.paso if i in v else 0
        ctx.scene.radiata_indice = v[k % len(v)]
        return {"FINISHED"}


class RADIATA_OT_quitar(bpy.types.Operator):
    bl_idname = "radiata.quitar"
    bl_label = "Quitar animación"
    bl_description = "Deja al personaje en su pose normal"

    def execute(self, ctx):
        arm = esqueleto(ctx)
        if arm is None:
            return {"CANCELLED"}
        if tocando(ctx):
            bpy.ops.screen.animation_cancel(restore_frame=False)
        if arm.animation_data:
            arm.animation_data.action = None
        for h in arm.pose.bones:
            h.matrix_basis.identity()
        return {"FINISHED"}


class RADIATA_OT_huesos(bpy.types.Operator):
    bl_idname = "radiata.huesos"
    bl_label = "Ver u ocultar huesos"
    bl_description = "Muestra u oculta el esqueleto en la vista 3D"

    def execute(self, ctx):
        arm = esqueleto(ctx)
        if arm is None:
            return {"CANCELLED"}
        if ctx.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
        arm.data.show_bone_custom_shapes = False
        arm.data.display_type = "STICK"
        arm.hide_set(not arm.hide_get())
        return {"FINISHED"}


class RADIATA_PT_panel(bpy.types.Panel):
    bl_label = "Animaciones"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "Radiata"

    def draw(self, ctx):
        c = self.layout
        arm = esqueleto(ctx)
        if arm is None:
            c.label(text="Importa primero un .glb con animaciones", icon="INFO")
            return
        n = len(suyas(arm)) or len(bpy.data.actions)
        c.label(text="%s: %d animaciones" % (arm.name.replace("_Esqueleto", ""), n), icon="ARMATURE_DATA")
        if not len(bpy.data.actions):
            c.label(text="Este archivo no trae animaciones", icon="INFO")
            return
        c.prop(ctx.scene, "radiata_busca", text="", icon="VIEWZOOM")
        c.template_list("RADIATA_UL_lista", "", bpy.data, "actions", ctx.scene, "radiata_indice", rows=14)
        ac = arm.animation_data.action if arm.animation_data else None
        if ac:
            fps = ctx.scene.render.fps / (ctx.scene.render.fps_base or 1)
            d = ac.frame_range[1] - ac.frame_range[0]
            c.label(text="%d cuadros, %.1f s" % (round(d), d / fps), icon="TIME")
        f = c.row(align=True)
        f.operator("radiata.mover", text="", icon="TRIA_LEFT").paso = -1
        f.operator("screen.animation_play", text="Parar" if tocando(ctx) else "Animar", icon="PAUSE" if tocando(ctx) else "PLAY")
        f.operator("radiata.mover", text="", icon="TRIA_RIGHT").paso = 1
        c.operator("radiata.huesos", text="Ver huesos" if arm.hide_get() else "Ocultar huesos", icon="BONE_DATA")
        c.operator("radiata.quitar", icon="X")


CLASES = (RADIATA_UL_lista, RADIATA_OT_mover, RADIATA_OT_quitar, RADIATA_OT_huesos, RADIATA_PT_panel)


def register():
    for c in CLASES:
        bpy.utils.register_class(c)
    bpy.types.Scene.radiata_busca = bpy.props.StringProperty(name="Buscar", description="Escribe parte del nombre", options={"TEXTEDIT_UPDATE"})
    bpy.types.Scene.radiata_indice = bpy.props.IntProperty(name="Animación", default=-1, update=al_elegir)


def unregister():
    del bpy.types.Scene.radiata_indice
    del bpy.types.Scene.radiata_busca
    for c in reversed(CLASES):
        bpy.utils.unregister_class(c)


if __name__ == "__main__":
    register()
