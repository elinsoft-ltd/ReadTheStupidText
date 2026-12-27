namespace DinoReader;

/// <summary>The linked <c>SwitchablePurchases.cs</c> declares a platform factory that each app head implements; the tests make their own stores and never call it.</summary>
public static partial class PlatformPurchases
{
    public static partial IBookPurchases Create() => throw new NotSupportedException("no platform store in the tests");
}
