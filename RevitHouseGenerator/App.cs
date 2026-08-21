using Autodesk.Revit.UI;
using System.Reflection;

namespace RevitHouseGenerator;

public class App : IExternalApplication
{
    public Result OnStartup(UIControlledApplication application)
    {
        const string tabName = "REVITCONSTRUCT";
        try { application.CreateRibbonTab(tabName); } catch { }

        var panel = application.CreateRibbonPanel(tabName, "REVITCONSTRUCT");
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var button = new PushButtonData(
            "REVITCONSTRUCT_GenerateHouse",
            "REVITCONSTRUCT\nCasa",
            assemblyPath,
            typeof(GenerateHouseCommand).FullName!);
        panel.AddItem(button);
        return Result.Succeeded;
    }

    public Result OnShutdown(UIControlledApplication application) => Result.Succeeded;
}