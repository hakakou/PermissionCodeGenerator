using DevExpress.Data.Filtering;
using DevExpress.Persistent.Base;
using DevExpress.Xpo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

// HKTAG: Custom aggregate functions

namespace Haka.Xaf.PermissionCodeGenerator
{
    /// <summary>
    /// Register in constructor of common module, like this:
    /// <code>PermissionsCustomAggregate.Register();</code>
    /// </summary>
    public class PermissionsCustomAggregate : ICustomAggregate, ICustomAggregateQueryable
    {
        // https://docs.devexpress.com/XPO/401341/examples/how-to-implement-and-use-custom-aggregate-functions
        // https://github.com/DevExpress-Examples/XPO_how-to-implement-custom-aggregates

        private static readonly PermissionsCustomAggregate instance = new PermissionsCustomAggregate();

        public static void Register()
        {
            CriteriaOperator.RegisterCustomAggregate(instance);
        }

        public static void Unregister()
        {
            CriteriaOperator.UnregisterCustomAggregate(instance);
        }

        public string Name
        { get { return nameof(Permissions); } }

        Type ICustomAggregate.ResultType(params Type[] operands)
        {
            return typeof(string);
        }

        object ICustomAggregate.CreateEvaluationContext()
        {
            return new List<string>();
        }

        bool ICustomAggregate.Process(object context, object[] operands)
        {
            var ctx = (List<string>)context;

            if (operands[0] is IPermissionPolicyObjectPermissionsObject p)
            {
                string str = p.ObjectPermissionsSummary();
                ctx.Add(str);
            }
            else if (operands[0] is IPermissionPolicyMemberPermissionsObject m)
            {
                string str = m.MemberPermissionsSummary();
                ctx.Add(str);
            }

            // Continue for all...
            return false;
        }

        object ICustomAggregate.GetResult(object context)
        {
            var ctx = (List<string>)context;
            return string.Join(" ■ ", ctx.ToArray());
        }

        MethodInfo ICustomAggregateQueryable.GetMethodInfo()
        {
            return typeof(PermissionsCustomAggregate).GetMethod(Name);
        }

        public static object Permissions<T>(IEnumerable<T> collection, Expression<Func<T, object>> arg)
        {
            throw new InvalidOperationException("This method should not be called explicitly.");
        }
    }
}

