namespace RevitHouseGenerator.Models;

public sealed class HouseParameters
{
    public double WidthMeters { get; init; } = 10;
    public double DepthMeters { get; init; } = 14;
    public double WallHeightMeters { get; init; } = 2.80;
    public double ExteriorWallThicknessMeters { get; init; } = 0.15;
    public double InteriorWallThicknessMeters { get; init; } = 0.10;
    public int Bedrooms { get; init; } = 2;
    public int Suites { get; init; } = 1;
    public int SocialBathrooms { get; init; } = 1;
    public bool IncludeCorridor { get; init; } = true;
    public double CorridorWidthMeters { get; init; } = 1.10;
}