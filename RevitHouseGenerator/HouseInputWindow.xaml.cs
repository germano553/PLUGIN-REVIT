using System.Globalization;
using System.Windows;
using RevitHouseGenerator.Models;

namespace RevitHouseGenerator;

public partial class HouseInputWindow : Window
{
    public HouseParameters Parameters { get; private set; } = new();

    public HouseInputWindow() => InitializeComponent();

    private void Generate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Parameters = new HouseParameters
            {
                WidthMeters = Number(WidthBox.Text),
                DepthMeters = Number(DepthBox.Text),
                WallHeightMeters = Number(HeightBox.Text),
                ExteriorWallThicknessMeters = Number(ExteriorBox.Text),
                InteriorWallThicknessMeters = Number(InteriorBox.Text),
                Bedrooms = Integer(BedroomsBox.Text),
                Suites = Integer(SuitesBox.Text),
                SocialBathrooms = Integer(BathroomsBox.Text),
                IncludeCorridor = CorridorBox.IsChecked == true,
                CorridorWidthMeters = Number(CorridorWidthBox.Text)
            };
            DialogResult = true;
        }
        catch
        {
            MessageBox.Show("Verifique os valores informados. Use números em metros.",
                "Dados inválidos", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static double Number(string text) =>
        double.Parse(text.Replace(',', '.'), CultureInfo.InvariantCulture);

    private static int Integer(string text) => int.Parse(text);
}