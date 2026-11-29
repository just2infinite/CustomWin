using CustomWin.Native.Memory;
namespace CustomWin.Services.Cleanup;

public static class MemoryCleaner
{
    /// <summary>Trims background processes' memory. Returns how much RAM became available.</summary>
    public static long Clean()
    {
        long before = MemoryInfo.Get().Available;
        MemoryInfo.TrimWorkingSets();
        Thread.Sleep(700);
        long after = MemoryInfo.Get().Available;
        return Math.Max(0, after - before);
    }
}
