namespace ClickIT;

/// <summary>All click settings plus target points (screen pixels).</summary>
public class ClickConfig
{
    public long IntervalMs { get; set; } = 1000;
    public long RandomMs { get; set; } = 0;
    public long HoldMs { get; set; } = 50;
    public int Jitter { get; set; } = 0;
    public int Repeat { get; set; } = 0;          // full cycles, 0 = unlimited
    public int StopAfterSec { get; set; } = 0;    // 0 = never
    public long StartDelayMs { get; set; } = 0;
    public string Button { get; set; } = "Left";
    public bool DoubleClick { get; set; } = false;
    public List<int[]> Points { get; set; } = new();
}
