namespace Phenomenon
{
    /// <summary>Отладочный автопилот: в редакторе мини-игры могут проходить себя сами (для проверки сцен).</summary>
    public static class Dev
    {
#if UNITY_EDITOR
        public static bool Auto;
#else
        public static readonly bool Auto = false;
#endif
    }
}
