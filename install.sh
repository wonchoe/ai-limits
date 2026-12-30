#!/bin/bash
# install.sh: run it in WSL. Builds AiLimits.exe with the C# compiler that is part of Windows, puts it into %LOCALAPPDATA%\AiLimits and starts it.
set -e
cd "$(dirname "$0")"
command -v python3 >/dev/null || { echo "python3 is needed in WSL"; exit 1; }
win=$(cd /mnt/c && cmd.exe /c 'echo %LOCALAPPDATA%' 2>/dev/null | tr -d '\r')
to=$(wslpath "$win")/AiLimits
net='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
mkdir -p "$to"
(cd /mnt/c && taskkill.exe /IM AiLimits.exe /F >/dev/null 2>&1) && sleep 1 || true   # a running program cannot be replaced
cp limits.py accounts.py widget/Widget.cs "$to/"
cd "$to"
"$(wslpath "$net")/csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /out:AiLimits.exe "/lib:$net\\WPF" \
  /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll "/r:$net\\System.Xaml.dll" \
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll Widget.cs
rm Widget.cs
[ "$1" = "--no-start" ] || powershell.exe -NoProfile -Command "Start-Process '$win\\AiLimits\\AiLimits.exe'"
echo "Installed: $win\\AiLimits\\AiLimits.exe"
