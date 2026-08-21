# REVITCONSTRUCT - Dynamo Python 3 / Revit 2026
# Use este arquivo em um nó "Python Script" configurado para Python 3.
#
# IN[0] deve receber um dicionário opcional:
# {
#   "largura": 10.0,
#   "profundidade": 14.0,
#   "altura_parede": 2.80,
#   "espessura_parede": 0.15
# }
#
# Se IN[0] estiver vazio, os valores padrão serão usados.

import clr

clr.AddReference("RevitAPI")
from Autodesk.Revit.DB import (
    FilteredElementCollector,
    Floor,
    FloorType,
    Level,
    Line,
    Transaction,
    UnitTypeId,
    UnitUtils,
    Wall,
    WallKind,
    WallType,
    XYZ,
    CurveLoop,
)

clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager


doc = DocumentManager.Instance.CurrentDBDocument
input_data = IN[0] if len(IN) > 0 and isinstance(IN[0], dict) else {}


def number(key, default):
    value = input_data.get(key, default)
    return float(str(value).replace(",", "."))


def meters(value):
    return UnitUtils.ConvertToInternalUnits(value, UnitTypeId.Meters)


width = meters(number("largura", 10.0))
depth = meters(number("profundidade", 14.0))
wall_height = meters(number("altura_parede", 2.80))
wall_thickness = meters(number("espessura_parede", 0.15))

if width < meters(5.0) or depth < meters(5.0):
    raise Exception("A casa precisa ter no mínimo 5 m de largura e profundidade.")

level = (
    FilteredElementCollector(doc)
    .OfClass(Level)
    .ToElements()
)
level = sorted(level, key=lambda item: item.Elevation)[0]

wall_types = [
    item
    for item in FilteredElementCollector(doc).OfClass(WallType).ToElements()
    if item.Kind == WallKind.Basic
]
if not wall_types:
    raise Exception("Nenhum tipo de parede básica foi encontrado.")
wall_type = min(wall_types, key=lambda item: abs(item.Width - wall_thickness))

floor_types = FilteredElementCollector(doc).OfClass(FloorType).ToElements()
if not floor_types:
    raise Exception("Nenhum tipo de piso foi encontrado.")
floor_type = floor_types[0]


def create_wall(transaction, x1, y1, x2, y2):
    curve = Line.CreateBound(XYZ(x1, y1, 0), XYZ(x2, y2, 0))
    Wall.Create(doc, curve, wall_type.Id, level.Id, wall_height, 0, False, False)


front_depth = max(meters(4.0), min(depth * 0.36, depth - meters(4.0)))
center_x = width / 2.0
social_divider = width * 0.55

transaction = Transaction(doc, "REVITCONSTRUCT - gerar casa térrea")
transaction.Start()
try:
    # Perímetro externo.
    create_wall(transaction, 0, 0, width, 0)
    create_wall(transaction, width, 0, width, depth)
    create_wall(transaction, width, depth, 0, depth)
    create_wall(transaction, 0, depth, 0, 0)

    # Área social frontal: sala e cozinha.
    create_wall(transaction, 0, front_depth, width, front_depth)
    create_wall(transaction, social_divider, 0, social_divider, front_depth)

    # Divisão posterior para duas alas de dormitórios.
    create_wall(transaction, center_x, front_depth, center_x, depth)

    # Faixa posterior de banheiro/serviço.
    bath_start = depth - meters(2.30)
    create_wall(transaction, center_x, bath_start, width, bath_start)

    # Piso da casa.
    boundary = CurveLoop()
    boundary.Append(Line.CreateBound(XYZ(0, 0, 0), XYZ(width, 0, 0)))
    boundary.Append(Line.CreateBound(XYZ(width, 0, 0), XYZ(width, depth, 0)))
    boundary.Append(Line.CreateBound(XYZ(width, depth, 0), XYZ(0, depth, 0)))
    boundary.Append(Line.CreateBound(XYZ(0, depth, 0), XYZ(0, 0, 0)))
    Floor.Create(doc, [boundary], floor_type.Id, level.Id)

    transaction.Commit()
    OUT = "REVITCONSTRUCT: casa térrea criada com sucesso."
except Exception:
    transaction.RollBack()
    raise