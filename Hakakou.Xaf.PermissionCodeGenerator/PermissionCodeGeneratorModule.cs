using System;
using System.Linq;
using DevExpress.ExpressApp;

namespace Hakakou.Xaf.PermissionCodeGenerator
{
    /// <summary>
    /// XAF module that provides permission code generation functionality.
    /// Add this module to your application's required modules to enable the "Permission Generator" 
    /// and "Permission Apply" actions in the Role list view.
    /// </summary>
    public class PermissionCodeGeneratorModule : ModuleBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PermissionCodeGeneratorModule"/> class.
        /// </summary>
        public PermissionCodeGeneratorModule()
        {
        }
    }
}
