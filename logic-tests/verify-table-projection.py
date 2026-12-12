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
print(f"Top front: y={project_y(top, front):.3f}; camera depth={front_depth:.6f}m; world z={front:.6f}m")
for label, y in (("Cloth upper edge", top), ("Cloth floor edge", 0)):
    edges = sorted(project_y(y, front + sign * thickness / 2) for sign in (-1, 1))
    print(f"{label} (including thickness): y={edges[0]:.3f}..{edges[1]:.3f}")
print(f"Top back unchanged: y={project_y(top, back):.3f}; world z={back:.6f}m")
feet_y = number(game.split("public static class Meiling", 1)[1], "FeetY")
cloth_bottom = project_y(0, front - thickness / 2)
assert front_y < cloth_bottom < feet_y
assert round(cloth_bottom) == 465
print(f"Cloth camera-side floor edge: {feet_y - cloth_bottom:.3f}px above feet y={feet_y:g}")

# RoomView still places each board at TableDepth(foot y); shortening the table
# must not move or resize the boards. All four feet are now outside the top.
for x, y, _ in re.findall(r"new CandelabraPlacementsEntry\(([\d.]+)d, ([\d.]+)d, ([\d.]+)d\)", game):
    p, _ = table_point(float(x), float(y))
    inside = front < p[2] < back and a[0] < p[0] < b[0]
    assert not inside and p[2] < front
    print(f"Candelabra foot ({x}, {y}): outside top; world z={p[2]:.6f}m (unchanged)")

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
assert "ZTest Always" in shader and "ZWrite Off" in shader
for name in ("MaidDepth", "VisitorDepth", "DishDepth", "WarningDepth"):
    print(f"{name}={number(unity, name):.6f}m: drawn over opaque cloth by ZTest Always")
print("Projection and placement checks passed")
