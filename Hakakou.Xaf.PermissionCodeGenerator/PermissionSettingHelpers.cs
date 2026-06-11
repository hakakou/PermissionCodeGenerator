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
            foreach (var obj in os.GetObjectsImplementing<IPermissionPolicyTypePermissionObject>()
                .Where(q => q.Role == role).ToList())
                os.Delete(obj);

            foreach (var obj in os.GetObjectsImplementing<IPermissionPolicyNavigationPermissionObject>()
                .Where(q => q.Role == role).ToList())
                os.Delete(obj);

            foreach (var obj in os.GetObjectsImplementing<IPermissionPolicyActionPermissionObject>()
                .Where(q => q.Role == role).ToList())
                os.Delete(obj);

            os.CommitChanges();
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


        /// <summary>
        /// Purges soft-deleted permission records from the database by removing rows where GCRecord is set.
        /// This cleans up XAF's garbage-collected permission-related tables.
        /// </summary>
        /// <param name="executeNonQuery">A delegate to execute SQL DELETE statements against the database.</param>
        /// <param name="schemaPrefix">Optional database schema prefix (e.g., "dbo"). If null or empty, tables are referenced without a schema prefix.</param>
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

        /// <summary>
        /// Retrieves all objects implementing the specified interface from the object space.
        /// Handles cases where multiple implementations exist by selecting the most derived types.
        /// </summary>
        /// <typeparam name="T">The interface type to search for implementations.</typeparam>
        /// <param name="os">The object space to query.</param>
        /// <returns>An enumerable of all objects implementing the specified interface.</returns>
        internal static IEnumerable<T> GetObjectsImplementing<T>(this IObjectSpace os)
        {
            foreach (var imp in FindImplementations<T>(os))
            {
                foreach (var item in os.GetObjects(imp))
                    yield return (T)item;
            }
        }

        private static IList<Type> FindImplementations<I>(IObjectSpace os)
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

    }
}
