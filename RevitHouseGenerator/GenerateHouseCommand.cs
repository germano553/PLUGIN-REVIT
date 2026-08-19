using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitHouseGenerator.Models;

namespace RevitHouseGenerator;

[Transaction(TransactionMode.Manual)]
public class GenerateHouseCommand : IExternalCommand
{
    public Result Execute(
        ExternalCommandData commandData,
        ref string message,
        ElementSet elements)
    {
        var uiDocument = commandData.Application.ActiveUIDocument;
        if (uiDocument?.Document is not { } document)
        {
            message = "Abra um projeto do Revit antes de gerar a casa.";
            return Result.Failed;
        }

        var window = new HouseInputWindow();
        if (window.ShowDialog() != true)
            return Result.Cancelled;

        try
        {
            var generator = new HouseGenerator(document);
            generator.Generate(window.Parameters);
            TaskDialog.Show("Gerador de Casas", "Casa térrea criada com sucesso.");
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}