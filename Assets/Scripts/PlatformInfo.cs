using UnityEngine;

public static class PlatformInfo
{
    public static bool IsPc
    {
        get
        {
#if UNITY_STANDALONE
            return true;
#elif UNITY_EDITOR
            return !Input.touchSupported;
#else
            return false;
#endif
        }
    }
}
