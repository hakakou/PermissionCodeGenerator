using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Utils;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.Base.Security;

namespace Haka.Xaf.PermissionCodeGenerator
{
    public static class RoleEditorHelpers
    {
        /// <summary>
        /// Run in override CustomizeTypesInfo of commmon module, like this:
        /// <code>RoleEditorHelpers.ExpandPermissionPolicyTypePermissionObject(typesInfo);</code>
        /// </summary>
        public static void ExpandPermissionPolicyTypePermissionObject(ITypesInfo typesInfo)
        {
            // new code
            ITypeInfo typePermissionObjectTypeInfo = typesInfo.FindTypeInfo(typeof(IPermissionPolicyTypePermissionObject));
            XafMemberInfo targetTypeMemberInfo = (XafMemberInfo)typePermissionObjectTypeInfo.FindMember("TargetType");
            targetTypeMemberInfo.RemoveAttributes<TypeConverterAttribute>();
            TypeConverterAttribute attribute = new TypeConverterAttribute(typeof(CustomSecurityTargetTypeConverter));
            targetTypeMemberInfo.AddAttribute(attribute);

            var ti = typePermissionObjectTypeInfo as DevExpress.ExpressApp.DC.TypeInfo;

            if (!ti.Members.Any(q => q.Name == "MemberSummary"))
                ti.CreateMember("MemberSummary", typeof(string), "MemberPermissions.Permissions(@This)");

            if (!ti.Members.Any(q => q.Name == "ObjectSummary"))
                ti.CreateMember("ObjectSummary", typeof(string), "ObjectPermissions.Permissions(@This)");
        }

        static IList<Type> FindImplementations<I>(IObjectSpace os)
        {
            var found = os.TypesInfo.PersistentTypes.Where(q => !q.IsAbstract && q.Implements<I>()).ToList();

            if (found.Count == 1)
                return new List<Type>() { found[0].Type };
            else if (found.Count == 0)
                return new List<Type>();

            bool doneAny = true;
            while (doneAny && found.Count > 1)
            {
                doneAny = false;
                foreach (var item in found.ToArray())
                {
                    if (found.RemoveAll(q => q != item && item.IsAssignableFrom(q)) > 0)
                        doneAny = true;
                }
            }

            return found.Select(q => q.Type).ToList();
        }

        public static IEnumerable<T> GetObjectsInt<T>(this IObjectSpace os)
        {
            foreach (var imp in FindImplementations<T>(os))
            {
                foreach (var item in os.GetObjects(imp))
                    yield return (T)item;
            }
        }
    }

    public class CustomSecurityTargetTypeConverter : SecurityTargetTypeConverter
    {
        protected override string GetClassCaption(string fullName)
        {
            int i = fullName.LastIndexOf(".");
            var name = i < 0 ? fullName : fullName.Substring(i + 1);

            var displayName = CaptionHelper.GetClassCaption(fullName);
            return $"{name} ({displayName})";
        }
    }
}
