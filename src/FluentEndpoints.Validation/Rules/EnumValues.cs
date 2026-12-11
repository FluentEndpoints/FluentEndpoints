using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

internal static class EnumValues<TEnum> where TEnum : struct, Enum
{
    private static readonly bool s_isFlags = typeof(TEnum).IsDefined(typeof(FlagsAttribute), inherit: false);
    private static readonly ulong s_declaredBits =
        Enum.GetValues<TEnum>().Aggregate(0UL, static (bits, value) => bits | Bits(value));

    public static bool IsValid(TEnum value) => s_isFlags ? (Bits(value) & ~s_declaredBits) == 0 : Enum.IsDefined(value);

    private static ulong Bits(TEnum value) => Unsafe.SizeOf<TEnum>() switch
    {
        1 => Unsafe.As<TEnum, byte>(ref value),
        2 => Unsafe.As<TEnum, ushort>(ref value),
        4 => Unsafe.As<TEnum, uint>(ref value),
        _ => Unsafe.As<TEnum, ulong>(ref value),
    };
}
