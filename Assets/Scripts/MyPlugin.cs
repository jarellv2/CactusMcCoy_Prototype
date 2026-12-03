using System.Runtime.InteropServices;
using UnityEngine;

public static class MyPlugin
{
    [DllImport("CactusPlugin", CallingConvention = CallingConvention.Cdecl)]
    private static extern int CalculateWeaponDamage(int baseDamage, int isBurstMode);

    public static int Damage { get; private set; } = 25;
    public static bool IsDllActive { get; private set; } = false;

    public static void UpdateWeaponDamage(int baseDamage, bool isBurstMode)
    {
        try
        {
            Damage = CalculateWeaponDamage(baseDamage, isBurstMode ? 1 : 0);
            IsDllActive = true;
        }
        catch (System.Exception e)
        {
            Damage = isBurstMode ? baseDamage * 2 : baseDamage;
            IsDllActive = false;
            Debug.LogWarning("CactusPlugin.dll fallback active: " + e.Message);
        }
    }
}