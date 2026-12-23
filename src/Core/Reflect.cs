using System;
using System.Reflection;

namespace LivePosition.Core
{
    public static class Reflect
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static object Read(object target, string member) => target == null ? null : Read(target.GetType(), target, member, out _);

        public static object Read(Type type, object target, string member, out Type memberType)
        {
            for (var t = type; t != null; t = t.BaseType)
                if (TryRead(t, target, member, out var value, out memberType)) return value;
            if (type != null)
                foreach (var t in type.GetInterfaces())
                    if (TryRead(t, target, member, out var value, out memberType)) return value;
            memberType = null;
            return null;
        }

        private static bool TryRead(Type type, object target, string member, out object value, out Type memberType)
        {
            value = null;
            memberType = null;
            var property = type.GetProperty(member, Any);
            if (property != null)
            {
                memberType = property.PropertyType;
                if (target != null || property.GetGetMethod(true).IsStatic) value = property.GetValue(target);
                return true;
            }
            var field = type.GetField(member, Any);
            if (field == null) return false;
            memberType = field.FieldType;
            if (target != null || field.IsStatic) value = field.GetValue(target);
            return true;
        }
    }
}
