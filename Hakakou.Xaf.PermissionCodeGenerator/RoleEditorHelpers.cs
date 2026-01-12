using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Utils;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.Base.Security;

namespace Hakakou.Xaf.PermissionCodeGenerator
{
    /// <summary>
    /// Provides helper methods for enhancing the XAF Role editor with additional functionality.
    /// </summary>
    public static class RoleEditorHelpers
    {
        /// <summary>
        /// Expands the <see cref="IPermissionPolicyTypePermissionObject"/> type info to include
        /// summary properties for member and object permissions.
        /// Call this method in the <c>CustomizeTypesInfo</c> override of your common module.
        /// </summary>
        /// <param name="typesInfo">The types info collection to customize.</param>
        /// <example>
        /// <code>
        /// public override void CustomizeTypesInfo(ITypesInfo typesInfo)
        /// {
        ///     base.CustomizeTypesInfo(typesInfo);
        ///     RoleEditorHelpers.ExpandPermissionPolicyTypePermissionObject(typesInfo);
        /// }
        /// </code>
        /// </example>
        public static void ExpandPermissionPolicyTypePermissionObject(ITypesInfo typesInfo)
        {
            // new code
            ITypeInfo typePermissionObjectTypeInfo = typesInfo.FindTypeInfo(typeof(IPermissionPolicyTypePermissionObject));
            XafMemberInfo targetTypeMemberInfo = (XafMemberInfo)typePermissionObjectTypeInfo.FindMember("TargetType");
            targetTypeMemberInfo.RemoveAttributes<TypeConverterAttribute>();
            TypeConverterAttribute attribute = new TypeConverterAttribute(typeof(Xaf.PermissionCodeGenerator.CustomSecurityTargetTypeConverter));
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

        /// <summary>
        /// Retrieves all objects implementing the specified interface from the object space.
        /// Handles cases where multiple implementations exist by selecting the most derived types.
        /// </summary>
        /// <typeparam name="T">The interface type to search for implementations.</typeparam>
        /// <param name="os">The object space to query.</param>
        /// <returns>An enumerable of all objects implementing the specified interface.</returns>
        public static IEnumerable<T> GetObjectsInt<T>(this IObjectSpace os)
        {
            foreach (var imp in FindImplementations<T>(os))
            {
                foreach (var item in os.GetObjects(imp))
                    yield return (T)item;
            }
        }
    }

    /// <summary>
    /// Custom type converter for security target types that displays both the class name and its caption.
    /// Format: "ClassName (DisplayName)"
    /// </summary>
    public class CustomSecurityTargetTypeConverter : SecurityTargetTypeConverter
    {
        /// <summary>
        /// Gets the class caption for display, combining the short class name with its localized caption.
        /// </summary>
        /// <param name="fullName">The full name of the class.</param>
        /// <returns>A formatted string showing "ClassName (DisplayCaption)".</returns>
        protected override string GetClassCaption(string fullName)
        {
            int i = fullName.LastIndexOf(".");
            var name = i < 0 ? fullName : fullName.Substring(i + 1);

            var displayName = CaptionHelper.GetClassCaption(fullName);
            return $"{name} ({displayName})";
        }
    }
}
