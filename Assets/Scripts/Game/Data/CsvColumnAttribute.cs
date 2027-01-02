using System;

namespace com.FortunePunch.Data
{
    // Название колонки в CSV, если оно отличается от имени поля.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class CsvColumnAttribute : Attribute
    {
        public readonly string Name;

        public CsvColumnAttribute(string name) => Name = name;
    }
}
