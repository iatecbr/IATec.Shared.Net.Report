namespace System;
// Generic Enum helpers missing from .NET Framework.
internal static class EnumShims
{
    extension(Enum)
    {
        public static bool IsDefined<TEnum>(TEnum value)
            where TEnum : struct, Enum => Enum.IsDefined(typeof(TEnum), value);
    }
}
