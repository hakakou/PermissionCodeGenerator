using DevExpress.Data.Filtering;
using DevExpress.Persistent.Base;
using DevExpress.Xpo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Hakakou.Xaf.PermissionCodeGenerator
{
    /// <summary>
    /// Custom aggregate function that summarizes permissions for display in XAF list views.
    /// Register in the constructor of your common module using <c>PermissionsCustomAggregate.Register();</c>
    /// </summary>
    /// <example>
    /// <code>
    /// public YourModule()
    /// {
    ///     PermissionsCustomAggregate.Register();
    /// }
    /// </code>
    /// </example>
    public class PermissionsCustomAggregate : ICustomAggregate, ICustomAggregateQueryable
    {
        // https://docs.devexpress.com/XPO/401341/examples/how-to-implement-and-use-custom-aggregate-functions
        // https://github.com/DevExpress-Examples/XPO_how-to-implement-custom-aggregates

        private static readonly Xaf.PermissionCodeGenerator.PermissionsCustomAggregate instance = new Xaf.PermissionCodeGenerator.PermissionsCustomAggregate();

        /// <summary>
        /// Registers the custom aggregate function with the criteria operator system.
        /// Call this method once during application startup.
        /// </summary>
        public static void Register()
        {
            CriteriaOperator.RegisterCustomAggregate(instance);
        }

        /// <summary>
        /// Unregisters the custom aggregate function from the criteria operator system.
        /// </summary>
        public static void Unregister()
        {
            CriteriaOperator.UnregisterCustomAggregate(instance);
        }

        /// <summary>
        /// Gets the name of the custom aggregate function.
        /// </summary>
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
            return typeof(Xaf.PermissionCodeGenerator.PermissionsCustomAggregate).GetMethod(Name);
        }

        /// <summary>
        /// Placeholder method for the Permissions aggregate function.
        /// This method should not be called directly; it is used by the expression system.
        /// </summary>
        /// <typeparam name="T">The type of items in the collection.</typeparam>
        /// <param name="collection">The collection to aggregate.</param>
        /// <param name="arg">The expression to evaluate for each item.</param>
        /// <returns>This method always throws an exception if called directly.</returns>
        /// <exception cref="InvalidOperationException">Always thrown if this method is called explicitly.</exception>
        public static object Permissions<T>(IEnumerable<T> collection, Expression<Func<T, object>> arg)
        {
            throw new InvalidOperationException("This method should not be called explicitly.");
        }
    }
}

