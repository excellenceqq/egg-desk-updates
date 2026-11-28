$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$a=[Reflection.Assembly]::LoadFrom("$PSScriptRoot\ServerHopper.exe")
$excluded=New-Object 'System.Collections.Generic.HashSet[string]'
$rows=foreach($n in 4,1,2,5){
    $v=New-Object Server
    $v.id=[guid]::NewGuid().ToString()
    $v.playing=$n
    $v.maxPlayers=5
    $v
}
if([Servers]::Pick([Server[]]$rows,$excluded,10).playing -ne 1){throw 'Ranking'}
[void]$excluded.Add($rows[1].id)
if([Servers]::Pick([Server[]]$rows,$excluded,3).playing -ne 2){throw 'Exclusion'}
if([Servers]::Pick([Server[]]$rows,$excluded,1)){throw 'Limit'}
if([Servers]::Pick([Server[]]@($rows[3]),$excluded,10)){throw 'Full server'}
$rows[0].ping=12
$rows[2].ping=54
if([Servers]::Rank([Server[]]$rows,$excluded,10,1).playing -ne 2){throw 'Occupancy first'}
if([Servers]::Rank([Server[]]$rows,$excluded,3,2).playing -ne 2){throw 'Balanced limit'}
$rows[2].playing=0
if([Servers]::Rank([Server[]]$rows,$excluded,10,0).playing -ne 0){throw 'Empty server'}

if([State]::Valid('123&x=y')){throw 'Invalid place'}
$instance=[guid]::NewGuid().ToString()
if([Servers]::DirectJoin('107778070777162',$instance) -cne "roblox://placeId=107778070777162&gameInstanceId=$instance"){throw 'Direct join URI'}
$tmp=Join-Path $env:TEMP ([guid]::NewGuid().ToString())
Expand-Archive ServerHopper-Windows.zip $tmp
foreach($cycle in 1,2){
    $proc=Start-Process (Join-Path $tmp ServerHopper.exe) -ArgumentList '--smoke-test' -WorkingDirectory $tmp -PassThru -WindowStyle Hidden
    try{
        if(!$proc.WaitForExit(15000)){throw 'Window smoke test timeout'}
        if($proc.ExitCode -ne 0){throw "Application exited with $($proc.ExitCode)"}
    }finally{if(!$proc.HasExited){$proc.Kill()};$proc.Dispose()}
}
Write-Output 'Ranking, exclusions, portable startup, overlay and shutdown passed.'