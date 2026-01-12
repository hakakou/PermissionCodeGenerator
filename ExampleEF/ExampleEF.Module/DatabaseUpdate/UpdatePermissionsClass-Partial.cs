using DevExpress.ExpressApp;
using ExampleEF.Module.BusinessObjects;
using Hakakou.Xaf.PermissionCodeGenerator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public partial class UpdatePermissionsClass
{
    DevExpress.Xpo.GuidGenerationMode orgGuidMode = DevExpress.Xpo.XpoDefault.GuidGenerationMode;

    partial void BeforeUpdate(IObjectSpace os)
    {
    }

    partial void AfterUpdate(IObjectSpace os)
    {
        var db = os.ServiceProvider.GetService<ExampleEFEFCoreDbContext>();
        PermissionSettingHelpers.PurgeDeletedPermissionRecords(q =>
            db.Database.ExecuteSqlRaw(q));
    }
}