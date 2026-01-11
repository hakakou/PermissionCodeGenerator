using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.Persistent.Base;

namespace Haka.Xaf.PermissionCodeGenerator
{
    public class PermissionCodeGeneratorController : ObjectViewController<ListView, IPermissionPolicyRole>
    {
        private readonly SimpleAction actionCodeGenerator;
        private readonly SimpleAction actionApply;

        public PermissionCodeGeneratorController()
        {
            actionCodeGenerator = new SimpleAction(this, "PermissionCodeGeneratorCreateAction", PredefinedCategory.View)
            {
                SelectionDependencyType = SelectionDependencyType.Independent,
                Caption = "Permission Generator",
                ImageName = "ModelEditor_GenerateContent",
            };
            actionCodeGenerator.Execute += Action_CodeGenerator;

            actionApply = new SimpleAction(this, "PermissionCodeGeneratorApplyAction", PredefinedCategory.View)
            {
                ConfirmationMessage = "This will recreate all permissions. Are you sure?",
                SelectionDependencyType = SelectionDependencyType.Independent,
                Caption = "Permission Apply",
                ImageName = "Warning",
            };
            actionApply.Execute += Action_Apply;
        }

        protected override void OnActivated()
        {
            base.OnActivated();
            var isAdmin = SecuritySystem.CurrentUser is IPermissionPolicyUser user && user.Roles.Any(q => q.IsAdministrative);

            actionCodeGenerator.Active["AllowForAdmin"] = isAdmin;
            actionApply.Active["AllowForAdmin"] = isAdmin;
        }

        private void Action_Apply(object sender, SimpleActionExecuteEventArgs e)
        {
            var componentType = Application.Modules
                .Select(q => q.GetType().Assembly)
                .SelectMany(a => a.GetTypes())
                .Where(q => !q.IsInterface && typeof(IUpdatePermissions).IsAssignableFrom(q))
                .FirstOrDefault();

            if (componentType == null)
                throw new Exception("Cannot find type IUpdatePermissions");

            var updater = componentType.GetConstructor(Type.EmptyTypes).Invoke(new object[0]) as IUpdatePermissions;

            var os = Application.CreateObjectSpace();
            updater.UpdatePermissions(os);
            os.CommitChanges();
            View.ObjectSpace.Refresh();

            var warnings = CheckAllNavigationPermissions(os, Application).ToList();
            if (warnings.Any())
            {
                var paramObjectSpace = Application.CreateObjectSpace(typeof(CodeResultWindowParameters));
                var param = paramObjectSpace.CreateObject<CodeResultWindowParameters>();
                param.Code = string.Join(Environment.NewLine, warnings);
                paramObjectSpace.CommitChanges();

                var view = Application.CreateDetailView(paramObjectSpace, param);
                view.Caption = "Permission code generator results";
                view.ViewEditMode = ViewEditMode.View;
                view.AllowDelete["RO"] = false;
                view.AllowEdit["RO"] = false;
                view.AllowNew["RO"] = false;

                e.ShowViewParameters.CreatedView = view;
                e.ShowViewParameters.TargetWindow = TargetWindow.NewModalWindow;
                e.ShowViewParameters.Controllers.Add(Application.CreateController<DialogController>());
            }
        }

        public static IEnumerable<string> CheckAllNavigationPermissions(IObjectSpace objectSpace, XafApplication application)
        {
            // https://supportcenter.devexpress.com/ticket/details/t1041984/from-module-updater-how-to-check-if-a-path-passed-to-addnavigationpermission-is-actually/

            var navigationItems = ((IModelApplicationNavigationItems)application.Model).NavigationItems;

            foreach (IPermissionPolicyNavigationPermissionObject navigationPermission in
                    objectSpace.GetObjectsInt<IPermissionPolicyNavigationPermissionObject>())
            {
                if (!navigationItems.AllItems.OfType<IModelNavigationItemPath>()
                      .Any(i => i.ItemPath == navigationPermission.ItemPath) &&

                    !navigationItems.AllItems.OfType<IModelNavigationItemPath>()
                      .Any(i => i.ItemPath.StartsWith(navigationPermission.ItemPath + "/")))
                {
                    yield return $"Invalid ItemPath: {navigationPermission.ItemPath}";
                }
            }
        }

        private void Action_CodeGenerator(object sender, SimpleActionExecuteEventArgs e)
        {
            var os = Application.CreateObjectSpace(typeof(IPermissionPolicyRole));
            var generator = new PermissionCodeGenerator(os, Application);
            generator.Execute();

            var paramObjectSpace = Application.CreateObjectSpace(typeof(CodeResultWindowParameters));
            var param = paramObjectSpace.CreateObject<CodeResultWindowParameters>();
            param.Code = string.Join(Environment.NewLine, generator.Output);
            paramObjectSpace.CommitChanges();

            // Open window in main frame, so it's as wide as possible.
            var view = Application.CreateDetailView(paramObjectSpace, param);
            view.Caption = "Permission code generator results";
            view.ViewEditMode = ViewEditMode.View;
            view.AllowDelete["RO"] = false;
            view.AllowEdit["RO"] = false;
            view.AllowNew["RO"] = false;

            e.ShowViewParameters.CreatedView = view;
        }
    }

    public interface IUpdatePermissions
    {
        void UpdatePermissions(IObjectSpace ObjectSpace);
    }

    [DomainComponent]
    public class CodeResultWindowParameters
    {
        [ModelDefault("RowCount", "30")]
        [ToolTip("Copy & paste this code")]
        public string Code { get; set; }
    }
}
