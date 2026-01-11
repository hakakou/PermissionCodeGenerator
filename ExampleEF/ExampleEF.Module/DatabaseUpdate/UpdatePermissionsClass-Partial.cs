using DevExpress.ExpressApp;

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