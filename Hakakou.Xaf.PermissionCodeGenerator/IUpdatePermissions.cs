using System;
using System.Linq;
using DevExpress.ExpressApp;

namespace Hakakou.Xaf.PermissionCodeGenerator
{
    /// <summary>
    /// Interface for class that can update permissions in an XAF application.
    /// The generated code implements this interface.
    /// </summary>
    public interface IUpdatePermissions
    {
        /// <summary>
        /// Updates all permissions using the provided object space.
        /// </summary>
        /// <param name="ObjectSpace">The object space to use for creating and updating permission objects.</param>
        void UpdatePermissions(IObjectSpace ObjectSpace);
    }
}
