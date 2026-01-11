Permission Code Generator
ExpressApp Framework XAF Module 

What this does...


Use Case: You are developing an XAF application and you want to be able to define roles and permissions using the standard XAF Role editor UI, and then generate C# code that represents those roles and permissions. This code can then be included in your code base, allowing you to recreate the same roles and permissions on new debug instances, or  other instances of your application (like on the production system) or for unit testing purposes.

Features:
  Code first approach to defining roles and permissions. Roles Object Permissions, Type Permissions, ,Navigation Permissions, Action Permissions are all supported.

How to use:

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

4) Click the button "Permission Generator". This will open a view with generated c# code that represent all the roles and their permissions. Select all and copy the code to clipboard.

5) Create a file named `UpdatePermissionsClass.cs` in the `DatabaseUpdate` folder for your XAF.Module project (this is needed only if you don't have it yet).

6) Paste the copied code into the `UpdatePermissionsClass.cs` file replacing all it's contents. If the editor does not format it automatically when pasting, you can format the code using Edit -> Advanced -> Format Document.

## Rewriting permissions on a different instance/database

Now the declared roles, object & type permissions and actions are part of the code base. You can do the following when deploying to another instance:

- Update the Roles manually. On the new instance login as Administrator, go to the Role page and click the button "Permission Apply". 
- You can also have the permissions updated automatically during the database update process. To do this, in the `DatabaseUpdate/Updater.cs` file, add the following:

```csharp
using Haka.Xaf.PermissionCodeGenerator;

public override void UpdateDatabaseAfterUpdateSchema()
{
    base.UpdateDatabaseAfterUpdateSchema();

#if DEBUG
    // In Release mode, always update permissions. In Debug, only for a new install.
    if (!ObjectSpace.GetObjectsQuery<PermissionPolicyRole>().Any())
#endif
    {
        new UpdatePermissionsClass().UpdatePermissions(ObjectSpace);
    }

    var defaultRole = ObjectSpace.FindRole<PermissionPolicyRole>("Default");
    var adminRole = ObjectSpace.FindRole<PermissionPolicyRole>("Admin");

#if !RELEASE
    // You can comment the following code out.
    // var defaultRole = CreateDefaultRole();
    // var adminRole = CreateAdminRole();
    
    // ObjectSpace.CommitChanges();     
    // Rest of the code to create first-time users.
#endif
    // Rest of custom update code...
}
```

About the code above: In DEBUG mode, the permissions are updated only if there are no roles in the database, on a first-time database initialization. This is useful if you often delete the database while developing,
or create temporary databases during unit testing.

In RELEASE mode, the permissions are always updated.

## Using version control for the roles and permissions

The generated code is basically a code first recration of all the roles, object and type permissions and allows actions and navigations. This makes it easy to use source code comparison tools to see what changed between versions of your application.

## Scenario: Fine tuning permissions on a deployed instance and bringing them back to the code base

As an administrator on a deployed instance or production system, you might modify roles and permissions to quickly address a business need. Later, you might want to bring those changes back into your code base. To do this, on the deployed instance click the "Permission Generator" button, copy the generated code and paste it back into your `UpdatePermissionsClass.cs` file, replacing the existing code. This way, you can synchronize your code base with the changes made on the deployed instance.

## Advanced scenario: Including custom code before and after the update

If you want to include custom code before or after the permission update, you can implement the partial methods in `UpdatePermissionsClass.cs` file, `BeforeUpdate` and `AfterUpdate` methods. Example:

```csharp
public partial class UpdatePermissionsClass
{
    DevExpress.Xpo.GuidGenerationMode orgGuidMode = DevExpress.Xpo.XpoDefault.GuidGenerationMode;

    partial void BeforeUpdate(IObjectSpace os)
    {
        DevExpress.Xpo.XpoDefault.GuidGenerationMode = DevExpress.Xpo.GuidGenerationMode.UuidCreateSequential;
    }

    partial void AfterUpdate(IObjectSpace os)
    {
        DevExpress.Xpo.XpoDefault.GuidGenerationMode = orgGuidMode;
    }
}
```


Compatibility: the module supports both EF Core and XPO database providers, and both Blazor and WinForms XAF applications.

License: MIT License
