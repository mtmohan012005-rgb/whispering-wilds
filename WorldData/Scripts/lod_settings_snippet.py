def make_settings(pct, screen_size=None):
    s = unreal.StaticMeshReductionSettings()
    s.percent_triangles = pct
    if screen_size is not None:
        s.screen_size = screen_size
    return s


def make_rich_settings(pct):
    s = unreal.MeshReductionSettings()
    s.percent_triangles = pct
    s.recalculate_normals = True
    return s
