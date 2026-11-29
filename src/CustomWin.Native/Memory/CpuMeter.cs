using CustomWin.Native.Interop;
namespace CustomWin.Native.Memory;

/// <summary>CPU load in percent between two Read() calls (no performance-counter package needed).</summary>
public sealed class CpuMeter
{
    long _idle, _kernel, _user;
    bool _has;

    public double Read()
    {
        NativeExtras.GetSystemTimes(out var idle, out var kernel, out var user);
        double result = 0;
        if (_has)
        {
            long total = (kernel - _kernel) + (user - _user);          // kernel time includes idle time
            if (total > 0) result = (total - (idle - _idle)) * 100.0 / total;
        }
        _idle = idle; _kernel = kernel; _user = user; _has = true;
        return Math.Clamp(result, 0, 100);
    }
}
