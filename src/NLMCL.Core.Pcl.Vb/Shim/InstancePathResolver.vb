' 实例路径解析：直接问 PCL 的 McInstance.PathIndie。
' 版本隔离规则（版本目录下有 mods/saves 就隔离、否则看全局设置）由 PCL 决定，
' 我们自己猜必然出错——之前「Mod 管理」和实际启动就是两套目录。

Imports System.IO
Imports NLMCL.Abstractions

Public NotInheritable Class PclInstancePathResolver
    Implements IInstancePathResolver

    Public Function GetGameDirectory(minecraftDirectory As String, versionId As String) As String _
        Implements IInstancePathResolver.GetGameDirectory

        If String.IsNullOrWhiteSpace(minecraftDirectory) OrElse String.IsNullOrWhiteSpace(versionId) Then
            Throw New ArgumentException("游戏目录或版本 ID 为空。")
        End If

        Dim versionFolder = Path.Combine(minecraftDirectory, "versions", versionId)
        If Not Directory.Exists(versionFolder) Then
            Throw New DirectoryNotFoundException("未找到版本目录：" & versionFolder)
        End If

        Return StaRunner.Run(
            Function()
                McFolderSelected = minecraftDirectory.TrimEnd("\"c) & "\"
                Dim instance As New McInstance(versionFolder)
                Return instance.PathIndie.TrimEnd("\"c)
            End Function)
    End Function

End Class