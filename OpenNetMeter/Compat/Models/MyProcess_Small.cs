namespace OpenNetMeter.Models;

public class MyProcess_Small
{
    public string? Name { get; set; }
    // Fields (not properties) so packet capture and the per-second drain can use Interlocked operations.
    public long CurrentDataRecv;
    public long CurrentDataSend;

    public MyProcess_Small(string nameP, long currentDataRecvP, long currentDataSendP)
    {
        Name = nameP;
        CurrentDataRecv = currentDataRecvP;
        CurrentDataSend = currentDataSendP;
    }
}
