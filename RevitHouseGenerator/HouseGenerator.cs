using Autodesk.Revit.DB;
using RevitHouseGenerator.Models;

namespace RevitHouseGenerator;

public sealed class HouseGenerator
{
    private readonly Document _document;

    public HouseGenerator(Document document) => _document = document;

    public void Generate(HouseParameters p)
    {
        Validate(p);
        var width = UnitUtils.ConvertToInternalUnits(p.WidthMeters, UnitTypeId.Meters);
        var depth = UnitUtils.ConvertToInternalUnits(p.DepthMeters, UnitTypeId.Meters);
        var height = UnitUtils.ConvertToInternalUnits(p.WallHeightMeters, UnitTypeId.Meters);
        var exterior = UnitUtils.ConvertToInternalUnits(p.ExteriorWallThicknessMeters, UnitTypeId.Meters);
        var interior = UnitUtils.ConvertToInternalUnits(p.InteriorWallThicknessMeters, UnitTypeId.Meters);

        using var transaction = new Transaction(_document, "Gerar casa térrea");
        transaction.Start();

        var level = EnsureGroundLevel();
        var wallType = FindWallType(exterior);
        var interiorWallType = FindWallType(interior);

        CreateBoundaryWalls(width, depth, height, level, wallType);
        CreateRoomLayout(p, width, depth, height, level, interiorWallType);
        CreateFloor(width, depth, level);

        transaction.Commit();
    }

    private void CreateBoundaryWalls(double width, double depth, double height, Level level, WallType type)
    {
        var lines = new[]
        {
            Line.CreateBound(new XYZ(0, 0, 0), new XYZ(width, 0, 0)),
            Line.CreateBound(new XYZ(width, 0, 0), new XYZ(width, depth, 0)),
            Line.CreateBound(new XYZ(width, depth, 0), new XYZ(0, depth, 0)),
            Line.CreateBound(new XYZ(0, depth, 0), new XYZ(0, 0, 0))
        };
        foreach (var line in lines)
            Wall.Create(_document, line, type.Id, level.Id, height, 0, false, false);
    }

    private void CreateRoomLayout(
        HouseParameters p, double width, double depth, double height,
        Level level, WallType wallType)
    {
        var requestedCorridor = p.IncludeCorridor
            ? UnitUtils.ConvertToInternalUnits(p.CorridorWidthMeters, UnitTypeId.Meters)
            : 0;
        var frontDepth = Math.Clamp(
            depth * 0.36,
            UnitUtils.ConvertToInternalUnits(4.0, UnitTypeId.Meters),
            depth - UnitUtils.ConvertToInternalUnits(4.0, UnitTypeId.Meters));
        var corridor = Math.Min(requestedCorridor, width * 0.18);
        var corridorLeft = (width - corridor) / 2.0;
        var corridorRight = corridorLeft + corridor;

        // Planta-base: setor social na frente, dormitórios e serviços no fundo.
        CreateWall(0, frontDepth, width, frontDepth, height, level, wallType);
        var socialDivider = width * 0.55;
        CreateWall(socialDivider, 0, socialDivider, frontDepth, height, level, wallType);

        if (corridor > 0)
        {
            CreateWall(corridorLeft, frontDepth, corridorLeft, depth, height, level, wallType);
            CreateWall(corridorRight, frontDepth, corridorRight, depth, height, level, wallType);
            CreateRoom(level, "Circulação", corridorLeft + corridor / 2, (frontDepth + depth) / 2);
        }
        else
        {
            // Mesmo sem corredor, o fundo precisa ter duas alas fechadas
            // para que os quartos e banheiros formem Rooms válidos.
            CreateWall(corridorLeft, frontDepth, corridorLeft, depth, height, level, wallType);
        }

        CreateRoom(level, "Sala de estar", socialDivider / 2, frontDepth / 2);
        CreateRoom(level, "Cozinha", (socialDivider + width) / 2, frontDepth / 2);

        var leftWing = corridorLeft;
        var rightWing = width - corridorRight;
        var bedroomStartY = frontDepth;
        var bathDepth = UnitUtils.ConvertToInternalUnits(2.30, UnitTypeId.Meters);
        var bathStartY = depth - bathDepth;
        var totalBathrooms = Math.Max(1, p.SocialBathrooms + p.Suites);

        // Banheiros ficam agrupados na faixa posterior do setor de serviços.
        CreateWall(corridorRight, bathStartY, width, bathStartY, height, level, wallType);
        for (var i = 1; i < totalBathrooms; i++)
        {
            var x = corridorRight + rightWing * i / totalBathrooms;
            CreateWall(x, bathStartY, x, depth, height, level, wallType);
        }

        for (var i = 0; i < totalBathrooms; i++)
        {
            var x1 = corridorRight + rightWing * i / totalBathrooms;
            var x2 = corridorRight + rightWing * (i + 1) / totalBathrooms;
            var name = i < p.Suites ? $"Banheiro da suíte {i + 1}" : "Banheiro social";
            CreateRoom(level, name, (x1 + x2) / 2, (bathStartY + depth) / 2);
        }

        // Os quartos são distribuídos em duas alas, evitando uma sala estreita.
        var leftBedrooms = (p.Bedrooms + 1) / 2;
        var rightBedrooms = p.Bedrooms - leftBedrooms;
        CreateBedroomWing(level, "Quarto", leftBedrooms, 0, corridorLeft,
            bedroomStartY, bathStartY, height, wallType, p.Suites);
        CreateBedroomWing(level, "Quarto", rightBedrooms, corridorRight, width,
            bedroomStartY, bathStartY, height, wallType, Math.Max(0, p.Suites - leftBedrooms));
    }

    private void CreateBedroomWing(
        Level level, string baseName, int count, double x1, double x2,
        double y1, double y2, double height, WallType wallType, int suites)
    {
        if (count <= 0 || x2 - x1 < UnitUtils.ConvertToInternalUnits(2.40, UnitTypeId.Meters))
            return;

        for (var i = 1; i < count; i++)
        {
            var y = y1 + (y2 - y1) * i / count;
            CreateWall(x1, y, x2, y, height, level, wallType);
        }

        for (var i = 0; i < count; i++)
        {
            var lower = y1 + (y2 - y1) * i / count;
            var upper = y1 + (y2 - y1) * (i + 1) / count;
            var name = i < suites ? $"Suíte {i + 1}" : $"{baseName} {i + 1}";
            CreateRoom(level, name, (x1 + x2) / 2, (lower + upper) / 2);
        }
    }

    private void CreateRoom(Level level, string name, double x, double y)
    {
        try
        {
            var room = _document.Create.NewRoom(level, new UV(x, y));
            room.Name = name;
        }
        catch (Autodesk.Revit.Exceptions.InvalidOperationException)
        {
            // A Room can fail when the project has an existing boundary conflict.
            // The walls are kept so the user can repair or place the Room manually.
        }
    }

    private void CreateWall(
        double x1, double y1, double x2, double y2, double height,
        Level level, WallType type)
    {
        var line = Line.CreateBound(new XYZ(x1, y1, 0), new XYZ(x2, y2, 0));
        Wall.Create(_document, line, type.Id, level.Id, height, 0, false, false);
    }

    private void CreateFloor(double width, double depth, Level level)
    {
        var curveLoop = new CurveLoop();
        curveLoop.Append(Line.CreateBound(new XYZ(0, 0, 0), new XYZ(width, 0, 0)));
        curveLoop.Append(Line.CreateBound(new XYZ(width, 0, 0), new XYZ(width, depth, 0)));
        curveLoop.Append(Line.CreateBound(new XYZ(width, depth, 0), new XYZ(0, depth, 0)));
        curveLoop.Append(Line.CreateBound(new XYZ(0, depth, 0), new XYZ(0, 0, 0)));

        var floorType = new FilteredElementCollector(_document)
            .OfClass(typeof(FloorType))
            .Cast<FloorType>()
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Nenhum tipo de piso foi encontrado no projeto.");

        Floor.Create(_document, new[] { curveLoop }, floorType.Id, level.Id);
    }

    private Level EnsureGroundLevel()
    {
        return new FilteredElementCollector(_document)
            .OfClass(typeof(Level))
            .Cast<Level>()
            .OrderBy(l => l.Elevation)
            .FirstOrDefault()
            ?? Level.Create(_document, 0);
    }

    private WallType FindWallType(double targetThickness)
    {
        var types = new FilteredElementCollector(_document)
            .OfClass(typeof(WallType))
            .Cast<WallType>()
            .Where(t => t.Kind == WallKind.Basic)
            .ToList();
        return types.OrderBy(t => Math.Abs(t.Width - targetThickness)).FirstOrDefault()
            ?? throw new InvalidOperationException("Nenhum tipo de parede básica foi encontrado.");
    }

    private static void Validate(HouseParameters p)
    {
        if (p.WidthMeters < 5 || p.DepthMeters < 5)
            throw new InvalidOperationException("A casa precisa ter no mínimo 5 m de largura e profundidade.");
        if (p.WallHeightMeters <= 2.20)
            throw new InvalidOperationException("A altura das paredes deve ser superior a 2,20 m.");
        if (p.Bedrooms < 1 || p.Suites < 0 || p.Suites > p.Bedrooms)
            throw new InvalidOperationException("A quantidade de suítes deve estar entre zero e o número de quartos.");
    }
}