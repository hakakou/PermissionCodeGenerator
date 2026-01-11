using DevExpress.Data.Filtering;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Security;
using DevExpress.Persistent.Base;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Haka.Xaf.PermissionCodeGenerator
{
    public static class PermissionSettingHelperEx
    {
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

        public static IPermissionPolicyNavigationPermissionObject AddNavigationPermissionCheck(this IPermissionPolicyRole role, string itemPath, SecurityPermissionState? state, XafApplication application)
        {
            IPermissionPolicyNavigationPermissionObject permissionPolicyNavigationPermissionObject = role.EnsureNavigationPermission(itemPath);
            permissionPolicyNavigationPermissionObject.NavigateState = state;
            return permissionPolicyNavigationPermissionObject;
        }

        public static ROLE FindRole<ROLE>(this IObjectSpace objectSpace, string name) where ROLE : IPermissionPolicyRole
        {
            return objectSpace.FindObject<ROLE>(new BinaryOperator("Name", name));
        }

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
    }
}
