using System;
using System.Linq;
using System.Reflection;

namespace Haka.Xaf
{
    public static class HelperUtils
    {
        /// <summary>
        /// Gets a property or a nested property using dot.notation.
        /// </summary>
        /// <returns></returns>
        public static object GetPropertyValueEx(this object obj, string name)
        {
            if (obj == null || string.IsNullOrEmpty(name))
                return null;

            foreach (var part in name.Split('.'))
            {
                if (obj == null) return null;
                var type = obj.GetType();
                var prop = type.GetProperty(part, BindingFlags.Public | BindingFlags.Instance);
                if (prop == null) return null;
                obj = prop.GetValue(obj);
            }
            return obj;
        }
    }
}
