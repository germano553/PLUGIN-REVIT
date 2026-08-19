using Autodesk.Revit.UI;
using System.Reflection;

namespace RevitHouseGenerator;

public class App : IExternalApplication
{
    public Result OnStartup(UIControlledApplication application)
    {
        const string tabName = "Gerador de Casas";
        try { application.CreateRibbonTab(tabName); } catch { }

        var panel = application.CreateRibbonPanel(tabName, "Projeto Residencial");
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var button = new PushButtonData(
            "GenerateHouse",
            "Gerar\nCasa",
            assemblyPath,
            typeof(GenerateHouseCommand).FullName!);
        panel.AddItem(button);
        return Result.Succeeded;
    }

    public Result OnShutdown(UIControlledApplication application) => Result.Succeeded;
}