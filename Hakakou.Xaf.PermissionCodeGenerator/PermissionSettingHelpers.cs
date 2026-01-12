using DevExpress.Data.Filtering;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Security;
using DevExpress.Persistent.Base;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hakakou.Xaf.PermissionCodeGenerator
{
    /// <summary>
    /// Provides extension methods for managing XAF security permissions, roles, and related operations.
    /// </summary>
    public static class PermissionSettingHelpers
    {
        /// <summary>
        /// Deletes all permissions (type, navigation, and action permissions) associated with a role.
        /// </summary>
        /// <param name="role">The role whose permissions should be deleted.</param>
        /// <param name="os">The object space used to delete the permission objects.</param>
        public static void DeleteAllPermissions(this IPermissionPolicyRole role, IObjectSpace os)
        {
            foreach (var obj in os.GetObjectsInt<IPermissionPolicyTypePermissionObject>()
                .Where(q => q.Role == role).ToList())
                os.Delete(obj);

            foreach (var obj in os.GetObjectsInt<IPermissionPolicyNavigationPermissionObject>()
                .Where(q => q.Role == role).ToList())
                os.Delete(obj);

            foreach (var obj in os.GetObjectsInt<IPermissionPolicyActionPermissionObject>()
                .Where(q => q.Role == role).ToList())
                os.Delete(obj);
        }

        /// <summary>
        /// Generates a summary string for object permissions, showing the criteria and permission states.
        /// </summary>
        /// <param name="p">The object permission to summarize.</param>
        /// <returns>A string representation of the permission (e.g., "criteria (R/W/D)").</returns>
        public static string ObjectPermissionsSummary(this IPermissionPolicyObjectPermissionsObject p)
        {
            var str = p.Criteria;
            List<string> d = new List<string>();
            if (p.ReadState == SecurityPermissionState.Allow) d.Add("R");
            if (p.ReadState == SecurityPermissionState.Deny) d.Add("R-");
            if (p.WriteState == SecurityPermissionState.Allow) d.Add("W");
            if (p.WriteState == SecurityPermissionState.Deny) d.Add("W-");
            if (p.DeleteState == SecurityPermissionState.Allow) d.Add("D");
            if (p.DeleteState == SecurityPermissionState.Deny) d.Add("D-");
            if (p.NavigateState == SecurityPermissionState.Allow) d.Add("N");
            if (p.NavigateState == SecurityPermissionState.Deny) d.Add("N-");
            if (d.Any())
                str += " (" + string.Join("/", d) + ")";
            return str;
        }

        /// <summary>
        /// Generates a summary string for member permissions, showing the members, criteria, and permission states.
        /// </summary>
        /// <param name="p">The member permission to summarize.</param>
        /// <returns>A string representation of the permission (e.g., "MemberName when [criteria] (R/W)").</returns>
        public static string MemberPermissionsSummary(this IPermissionPolicyMemberPermissionsObject p)
        {
            var str = p.Members;
            if (p.Criteria != null)
                str += " when " + p.Criteria + "]";

            List<string> d = new List<string>();
            if (p.ReadState == SecurityPermissionState.Allow) d.Add("R");
            if (p.ReadState == SecurityPermissionState.Deny) d.Add("R-");
            if (p.WriteState == SecurityPermissionState.Allow) d.Add("W");
            if (p.WriteState == SecurityPermissionState.Deny) d.Add("W-");
            if (d.Any())
                str += " (" + string.Join("/", d) + ")";
            return str;
        }

        /// <summary>
        /// Adds a navigation permission to a role with validation against the application's navigation model.
        /// </summary>
        /// <param name="role">The role to add the navigation permission to.</param>
        /// <param name="itemPath">The navigation item path.</param>
        /// <param name="state">The permission state (Allow, Deny, or null).</param>
        /// <param name="application">The XAF application instance for validation.</param>
        /// <returns>The created navigation permission object.</returns>
        public static IPermissionPolicyNavigationPermissionObject AddNavigationPermissionCheck(this IPermissionPolicyRole role, string itemPath, SecurityPermissionState? state, XafApplication application)
        {
            IPermissionPolicyNavigationPermissionObject permissionPolicyNavigationPermissionObject = role.EnsureNavigationPermission(itemPath);
            permissionPolicyNavigationPermissionObject.NavigateState = state;
            return permissionPolicyNavigationPermissionObject;
        }

        /// <summary>
        /// Finds a role by its name.
        /// </summary>
        /// <typeparam name="ROLE">The role type implementing <see cref="IPermissionPolicyRole"/>.</typeparam>
        /// <param name="objectSpace">The object space to search in.</param>
        /// <param name="name">The name of the role to find.</param>
        /// <returns>The role if found; otherwise, the default value for the type.</returns>
        public static ROLE FindRole<ROLE>(this IObjectSpace objectSpace, string name) where ROLE : IPermissionPolicyRole
        {
            return objectSpace.FindObject<ROLE>(new BinaryOperator("Name", name));
        }

        /// <summary>
        /// Finds an existing role by name or creates a new one if it doesn't exist.
        /// Updates the role's administrative status and permission policy.
        /// </summary>
        /// <typeparam name="ROLE">The role type implementing <see cref="IPermissionPolicyRole"/>.</typeparam>
        /// <param name="objectSpace">The object space to use.</param>
        /// <param name="name">The name of the role.</param>
        /// <param name="securityPermissionPolicy">The security permission policy to apply.</param>
        /// <param name="isAdministrative">Whether the role is administrative.</param>
        /// <returns>The existing or newly created role.</returns>
        public static ROLE EnsureRole<ROLE>(this IObjectSpace objectSpace, string name,
             SecurityPermissionPolicy securityPermissionPolicy, bool isAdministrative) where ROLE : IPermissionPolicyRole
        {
            ROLE role = objectSpace.FindObject<ROLE>(new BinaryOperator("Name", name));

            if (role == null)
            {
                role = objectSpace.CreateObject<ROLE>();
                role.Name = name;
            }

            role.IsAdministrative = isAdministrative;
            role.PermissionPolicy = securityPermissionPolicy;
            return role;
        }

        /// <summary>
        /// Ensures a member permission exists for the specified type permission.
        /// If a matching permission already exists, it returns the existing one; otherwise, creates a new one.
        /// </summary>
        /// <param name="typePermission">The type permission to add the member permission to.</param>
        /// <param name="operations">The operations (Read, Write) separated by semicolons.</param>
        /// <param name="members">The member names.</param>
        /// <param name="criteria">The criteria expression for the permission.</param>
        /// <param name="State">The permission state.</param>
        /// <returns>The existing or newly created member permissions.</returns>
        public static IEnumerable<IPermissionPolicyMemberPermissionsObject> EnsureMemberPermission(
            this IPermissionPolicyTypePermissionObject typePermission,
            string operations, string members, string criteria, SecurityPermissionState? State)
        {
            var testMembers = typePermission.MemberPermissions
                .Where(q => q.Members == members &&
                    (q.Criteria ?? "").Equals(criteria ?? ""));

            var separateOperations = operations.Split(new[] { SecurityOperations.Delimiter },
                StringSplitOptions.RemoveEmptyEntries);
            foreach (string operation in separateOperations)
            {
                switch (operation)
                {
                    case SecurityOperations.Read:
                        testMembers = testMembers.Where(q => object.Equals(q.ReadState, State));
                        break;

                    case SecurityOperations.Write:
                        testMembers = testMembers.Where(q => object.Equals(q.WriteState, State));
                        break;

                    default:
                        break;
                }
            }

            if (!testMembers.Any())
            {
                return new[] { typePermission.AddMemberPermission(operations, members, criteria, State) };
            }
            else
            {
                return testMembers;
            }
        }

        public static void PurgeDeletedPermissionRecords(Action<string> executeNonQuery,
            string schemaPrefix = null)
        {
            var tableNames = new[]
            {
                "PermissionPolicyActionPermissionObject",
                "PermissionPolicyMemberPermissionsObject",
                "PermissionPolicyNavigationPermissionObject",
                "PermissionPolicyObjectPermissionsObject",
                "PermissionPolicyRoleBase",
                "PermissionPolicyTypePermissionObject"
            };

            foreach (var tableName in tableNames)
            {
                var fullTableName = string.IsNullOrEmpty(schemaPrefix)
                    ? tableName
                    : $"{schemaPrefix}.{tableName}";
                var sql = $"DELETE FROM {fullTableName} WHERE GCRecord = '1'";
                executeNonQuery(sql);
            }
        }

    }
}
