"""Offline projection check: python3 logic-tests/verify-table-projection.py.

Reads the current C# settings; no Unity, packages or generated assets needed.
Uses the inverse of ViewSpace.ToWorld to project world points back to virtual y.
"""
import math
from pathlib import Path
import re
import struct

root = Path(__file__).resolve().parents[1]
room = (root / "Assets/Scripts/Unity/RoomSettings.cs").read_text()
unity = (root / "Assets/Scripts/Unity/UnityConfig.cs").read_text()
game = (root / "Assets/Scripts/Game/Config.cs").read_text()


def number(source, name):
    return float(re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)", source)[1])


height = number(game, "VirtualHeight")
width = number(game, "VirtualWidth")
camera = tuple(map(float, re.search(
    r"CameraPosition = new Vector3\(([^)]+)\)", unity)[1].replace("f", "").split(",")))
s = math.sin(math.radians(number(unity, "CameraPitch")))
c = math.cos(math.radians(number(unity, "CameraPitch")))
tan = math.tan(math.radians(number(unity, "FieldOfView")) / 2)
top = number(room, "TableHeight")
thickness = number(room, "Thickness")


def table_point(x, y):
    v = (1 - 2 * y / height) * tan
    depth = (camera[1] - top) / (s - v * c)
    return (camera[0] + (2 * x / width - 1) * depth * tan * width / height,
            camera[1] + depth * (v * c - s),
            camera[2] + depth * (c + v * s)), depth


def board_point(x, y, depth):
    v = (1 - 2 * y / height) * tan
    return (camera[0] + (2 * x / width - 1) * depth * tan * width / height,
            camera[1] + depth * (v * c - s),
            camera[2] + depth * (c + v * s))


def project_y(y, z):
    dy, dz = y - camera[1], z - camera[2]
    return (1 - (c * dy + s * dz) / (-s * dy + c * dz) / tan) * height / 2


front_y = number(room, "TableFrontY")
front_point, front_depth = table_point(number(room, "HeadX"), front_y)
front = front_point[2]
back_y = number(game, "TableBackY")
a, _ = table_point(number(room, "TableLeft"), back_y)
b, _ = table_point(number(room, "TableRight"), back_y)
back, table_width = a[2], b[0] - a[0]
assert math.isclose(front_point[1], top)
assert math.isclose(project_y(top, front), front_y)
assert math.isclose(project_y(top, back), back_y)
print(f"Table: width={table_width:.3f}m; length={back-front:.3f}m; height={top:.3f}m")
print(f"Top front: y={project_y(top, front):.3f}; camera depth={front_depth:.6f}m; world z={front:.6f}m")
hem = top - number(room, "ClothDrop")
assert math.isclose(number(room, "ClothDrop") / top, 1 / 3)
for label, y in (("Cloth upper edge", top), ("Cloth hem", hem)):
    edges = sorted(project_y(y, front + sign * thickness / 2) for sign in (-1, 1))
    print(f"{label} (including thickness): y={edges[0]:.3f}..{edges[1]:.3f}")
print(f"Side hems: y={project_y(hem, back):.3f}..{project_y(hem, front):.3f}")
print(f"Top back unchanged: y={project_y(top, back):.3f}; world z={back:.6f}m")
feet_y = number(game.split("public static class Meiling", 1)[1], "FeetY")
floor = number(room, "Inset")
leg_inset, leg_width = number(room, "TableLegInset"), number(room, "TableLegWidth")
assert a[0]+leg_inset+leg_width/2 < b[0]-leg_inset-leg_width/2
for label, z in (("front", front+leg_inset), ("back", back-leg_inset)):
    low = project_y(floor, z-leg_width/2)
    high = project_y(top-thickness, z)
    assert high < project_y(hem, z) < low < feet_y
    print(f"Two {label} legs: top y={high:.3f}; bottom y={low:.3f} (nearest edge); height={top-thickness-floor:.3f}m")
assert floor < number(room, "TableShadowHeight") < hem
assert front_y < project_y(hem, front-thickness/2) < feet_y

# RoomView keeps all board feet at TableDepth(foot y). The cap centre on its
# top face uses the identical screen ray at a different depth, with its base
# projected 48px lower. All four feet are outside the shortened top.
for x, y, _ in re.findall(r"new CandelabraPlacementsEntry\(([\d.]+)d, ([\d.]+)d, ([\d.]+)d\)", game):
    x, y = float(x), float(y)
    p, _ = table_point(x, y)
    inside = front < p[2] < back and a[0] < p[0] < b[0]
    assert not inside and p[2] < front
    assert math.isclose(project_y(p[1], p[2]), y)
    floor_y = y + number(room, "StandFloorOffsetPixels")
    floor_ray = (1 - 2 * floor_y / height) * tan
    floor_depth = (camera[1] - floor) / (s - floor_ray * c)
    stand_z = floor_depth * (c + floor_ray * s)
    foot_ray = (1 - 2 * y / height) * tan
    stand_depth = stand_z / (c + foot_ray * s)
    stand = board_point(x, y, stand_depth)
    assert stand_depth > table_point(x, y)[1]  # behind the illustration
    assert math.isclose(project_y(stand[1], stand[2]), y)
    camera_depth = -s * (stand[1]-camera[1]) + c * (stand[2]-camera[2])
    screen_x = (1 + (stand[0]-camera[0]) / camera_depth / tan / (width/height)) * width/2
    assert math.isclose(screen_x, x)
    assert math.isclose(project_y(floor, stand[2]), floor_y)
    cap_half = number(room, "StandCapWidth") / 2
    cap_edges = sorted(project_y(stand[1], stand[2]+offset) for offset in (-cap_half, cap_half))
    base_half = number(room, "StandBaseWidth") / 2
    base_edges = sorted(project_y(floor, stand[2]+offset) for offset in (-base_half, base_half))
    assert cap_edges[0] < y < cap_edges[1] < base_edges[0]
    assert number(room, "StandBaseHeight") + number(room, "StandCapHeight") < stand[1]-floor
    assert base_edges[1] < 520  # above the control panel
    print(f"Candelabra ({x:g}, {y:g}): outside top; cap centre y={project_y(stand[1],stand[2]):.3f}; "
          f"cap face y={cap_edges[0]:.3f}..{cap_edges[1]:.3f}; "
          f"base bottom y={base_edges[0]:.3f}..{base_edges[1]:.3f}; height={stand[1]-floor:.3f}m; "
          f"column height={stand[1]-floor-number(room, 'StandCapHeight')-number(room, 'StandBaseHeight'):.3f}m")

# Food is a camera-facing illustration centred on HeadSeat, not a horizontal
# mesh. Check its centre against the top and its full screen rect against the
# top's projected silhouette, using the PNG dimensions RoomView uses.
seat = game.split("public static class HeadSeat", 1)[1]
seat_x, seat_y = number(seat, "X"), number(seat, "Y")
food = game.split("public static class FoodDraw", 1)[1]
food_width = number(food, "Width")
p = board_point(seat_x, seat_y, number(unity, "FoodDepth"))
assert front < p[2] < back and a[0] < p[0] < b[0]
print(f"Food centre: screen y={seat_y:g}; world height={p[1]:.6f}m (top={top:g}m)")
sizes = [("empty plate", number(food, "PlateHeight"))]
for path in sorted((root / "Assets/Art/Props").glob("food-*.png")):
    png_width, png_height = struct.unpack(">II", path.read_bytes()[16:24])
    sizes.append((path.stem, food_width * png_height / png_width))
for label, food_height in sizes:
    for x in (seat_x - food_width / 2, seat_x + food_width / 2):
        for y in (seat_y - food_height / 2, seat_y + food_height / 2):
            point, _ = table_point(x, y)
            assert front < point[2] < back and a[0] < point[0] < b[0], label
    print(f"{label}: screen y={seat_y-food_height/2:.3f}..{seat_y+food_height/2:.3f}; within top silhouette")

spacing = number(room, "RunnerMotifSpacing")
extent = number(room, "RunnerMotifLength") + number(room, "RunnerMotifStroke") / 2
runner = table_width * number(room, "RunnerFraction")
assert runner * number(room, "RunnerMotifWidthFraction") + number(room, "RunnerMotifStroke") / 2 < runner / 2
z, count = front + max(spacing, extent), 0
while z < back - extent:
    assert front <= z - extent and z + extent <= back
    count += 1
    z += spacing
assert count > 0
print(f"Runner motifs: {count}; all strokes inside top/runner")
assert number(room, "CarpetFront") < front - thickness / 2
print(f"Carpet front: world z={number(room, 'CarpetFront'):g}m; "
      f"screen y={project_y(number(room, 'Inset'), number(room, 'CarpetFront')):.3f}; extends ahead of cloth")

# Boards need not be physically in front: transparent pass ignores opaque depth.
shader = (root / "Assets/Scripts/Unity/Illustration.shader").read_text()
assert '"Queue"="Transparent"' in shader
assert '_ZTest ("Depth test", Float) = 8' in shader
assert "ZTest [_ZTest]" in shader and "ZWrite Off" in shader
for name in ("MaidDepth", "VisitorDepth", "DishDepth", "WarningDepth"):
    print(f"{name}={number(unity, name):.6f}m: drawn over opaque cloth by ZTest Always")
# The punished board shares the later Overlay camera with any fixable curtain.
# Order 41 then wins over 40; the ordinary Aya keeps her base camera and order 10.
view = (root / "Assets/Scripts/Unity/Views/RoomView.cs").read_text()
character = (root / "Assets/Scripts/Unity/Views/CharacterView.cs").read_text()
builder = (root / "Assets/Scripts/Editor/BuildRoomMenu.cs").read_text()
assert "fixable || foreground ?" in character
punished = view.split('if(a.Art=="aya-punished")', 1)[1].split("else", 1)[0]
assert "foreground:true" in punished and "Config.SunDraw.Glass" in punished
normal = view.split('"aya-flash"', 1)[1].split('double progress', 1)[0]
assert "UnityConfig.AyaDepth" in normal and "foreground:true" not in normal
assert "if (depth == PunishedAyaDepth) return 41" in unity
assert "if (depth == CurtainDepth) return 40" in unity
assert 'shadow.SetFloat("_ZTest",(float)CompareFunction.LessEqual)' in builder
print("Punished Aya: Overlay order 41 > curtain 40; ordinary Aya unchanged")
print("Projection and placement checks passed")
