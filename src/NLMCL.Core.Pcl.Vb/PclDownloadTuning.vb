' PCL 下载栈的运行参数适配。
'
' 只写 PCL 的设置项（pcl_settings.json 里的 ToolDownloadThread），
' 下载线程由 ModNet 在下次下载时读取。

Public NotInheritable Class PclDownloadTuning
    Implements NLMCL.Abstractions.IDownloadTuning

    Public Sub ApplyThreadCount(threads As Integer) Implements NLMCL.Abstractions.IDownloadTuning.ApplyThreadCount
        Settings.Set("ToolDownloadThread", Math.Max(1, Math.Min(32, threads)))
    End Sub

    Public Sub ApplySpeedLimit(megabytesPerSecond As Integer) Implements NLMCL.Abstractions.IDownloadTuning.ApplySpeedLimit
        Dim setting = NLMCL.Abstractions.DownloadSpeedLimits.ToPclSetting(megabytesPerSecond)
        Settings.Set("ToolDownloadSpeed", setting)
        ModNet.UpdateNetTaskSpeedLimitHigh(setting)
    End Sub

End Class
