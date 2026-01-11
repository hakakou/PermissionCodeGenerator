
1) Instal
- Add the NuGet package `Haka.Xaf.PermissionCodeGenerator` to your XAF.Module project.
- In your XAF.Module project, add the following in the Module.cs file:

```csharp
using Haka.Xaf.PermissionCodeGenerator;

public sealed class DashboardModule : ModuleBase
{
    public DashboardModule()
    {
        ...
        RequiredModuleTypes.Add(typeof(PermissionCodeGeneratorModule));
    }
}    
```

2) Run your project and login as an Administrator (must have the property `Is Administrative` set). You should see two new buttons on the toolbar: "Permission Generator" and "Permission Apply".

3) If needed, add/edit/delete roles based on your business requirements.

4) Click the button "Permission Generator"


2) Create a file named `UpdatePermissionsClass.cs` in the `DatabaseUpdate` folder for your XAF.Module project




Compatibility: the module supports both EF Core and XPO database providers, and both Blazor and WinForms XAF applications.

License: MIT License
