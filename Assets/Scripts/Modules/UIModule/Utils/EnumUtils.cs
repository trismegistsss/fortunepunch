using System;
using System.Collections.Generic;

namespace com.Modules.UIModule
{
    public static class EnumUtils
    {
        public static T GetAttributeOfType<T>(this Enum enumVal) where T : Attribute
        {
            var type = enumVal.GetType();
            var memberInfo = type.GetMember(enumVal.ToString());
            var attributes = memberInfo[0].GetCustomAttributes(typeof(T), false);
            return attributes.Length > 0 ? (T)attributes[0] : null;
        }

        public static T EnumFromString<T>(string value, T defaultValue)
        {
            if (string.IsNullOrEmpty(value)) return defaultValue;
            return Enum.IsDefined(typeof(T), value) ? (T)Enum.Parse(typeof(T), value) : defaultValue;
        }

        public static List<T> EnumToList<T>()
        {
            Type enumType = typeof(T);
            if (enumType.BaseType != typeof(Enum))
                throw new ArgumentException("T must be of type System.Enum");

            var values = Enum.GetValues(enumType);
            var list = new List<T>(values.Length);
            foreach (int val in values)
                list.Add((T)Enum.Parse(enumType, val.ToString()));
            return list;
        }
    }
}
