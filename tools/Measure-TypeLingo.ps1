<#
.SYNOPSIS
  Sample TypeLingo CPU and memory on a real Windows desktop.
.DESCRIPTION
  Run while TypeLingo is already open. No administrator privileges required.
  Measures process counters only (no typed text, file paths, clipboard, or network).
  CPU is normalized to all logical processors; one-core CPU is also reported.
  Optional Argos child worker memory/CPU is included separately in total figures.
#>
param(
    [ValidateRange(5,600)][int]$Seconds=30,
    [ValidateRange(250,2000)][int]$IntervalMs=1000,
    [ValidateSet('Idle','Online','Offline')][string]$Scenario='Idle'
)
$ErrorActionPreference='Stop'
$apps=@(Get-Process -Name TypeLingo -ErrorAction SilentlyContinue)
if($apps.Count -ne 1){throw 'Start exactly one TypeLingo.exe process before running the benchmark.'}
$rootId=$apps[0].Id
$cores=[Math]::Max(1,[Environment]::ProcessorCount)
$clock=[Diagnostics.Stopwatch]::StartNew()
function Get-Snapshot {
    $processes=@()
    $main=Get-Process -Id $rootId -ErrorAction Stop
    $processes+= $main
    try {
        $children=@(Get-CimInstance Win32_Process -Filter "ParentProcessId = $rootId" -ErrorAction Stop)
        foreach($child in $children){
            if($child.Name -match '^python(?:3)?\.exe$'){
                $worker=Get-Process -Id $child.ProcessId -ErrorAction SilentlyContinue
                if($null -ne $worker){$processes+= $worker}
            }
        }
    } catch { Write-Verbose 'Child worker query unavailable; app counters remain available.' }
    $values=@{}
    foreach($proc in $processes){
        try{
            $proc.Refresh()
            $values[$proc.Id]=[pscustomobject]@{
                Cpu=$proc.TotalProcessorTime.TotalSeconds
                Working=$proc.WorkingSet64
                Private=$proc.PrivateMemorySize64
            }
        } catch { }
    }
    return $values
}
$prev=Get-Snapshot
$last=$clock.Elapsed.TotalSeconds
$rows=@()
while($clock.Elapsed.TotalSeconds -lt $Seconds){
    Start-Sleep -Milliseconds $IntervalMs
    $now=Get-Snapshot
    $time=$clock.Elapsed.TotalSeconds
    $dt=[Math]::Max(.001,$time-$last)
    if(-not $now.ContainsKey($rootId)){throw 'TypeLingo exited during measurement.'}
    $appDelta=0.0;$totalDelta=0.0;$totalWorking=0.0;$totalPrivate=0.0
    foreach($id in $now.Keys){
        $cur=$now[$id]
        $totalWorking+=$cur.Working;$totalPrivate+=$cur.Private
        # A newly launched worker starts with zero CPU since its creation.
        $delta=if($prev.ContainsKey($id)){[Math]::Max(0,$cur.Cpu-$prev[$id].Cpu)}else{$cur.Cpu}
        $totalDelta+=$delta
        if($id -eq $rootId){$appDelta=$delta}
    }
    $rows+=[pscustomobject]@{
        AppCpu=100*$appDelta/($dt*$cores)
        AppCore=100*$appDelta/$dt
        TotalCpu=100*$totalDelta/($dt*$cores)
        AppWorking=$now[$rootId].Working/1MB
        AppPrivate=$now[$rootId].Private/1MB
        TotalWorking=$totalWorking/1MB
        TotalPrivate=$totalPrivate/1MB
    }
    $prev=$now;$last=$time
}
function Stat([string]$prop,[string]$kind){
    $m=$rows|Measure-Object -Property $prop -Maximum -Average
    if($kind -eq 'Peak'){return [Math]::Round($m.Maximum,2)}
    return [Math]::Round($m.Average,2)
}
$result=[pscustomobject]@{
    Scenario=$Scenario
    Samples=$rows.Count
    DurationSeconds=[Math]::Round($last,1)
    LogicalProcessors=$cores
    AppCpuPercentAvg=(Stat AppCpu Avg)
    AppCpuPercentPeak=(Stat AppCpu Peak)
    AppCpuOneCorePercentAvg=(Stat AppCore Avg)
    TotalCpuPercentAvg=(Stat TotalCpu Avg)
    AppWorkingSetMiBAvg=(Stat AppWorking Avg)
    AppWorkingSetMiBPeak=(Stat AppWorking Peak)
    AppPrivateMiBAvg=(Stat AppPrivate Avg)
    AppAndWorkerWorkingSetMiBAvg=(Stat TotalWorking Avg)
    AppAndWorkerWorkingSetMiBPeak=(Stat TotalWorking Peak)
    AppAndWorkerPrivateMiBAvg=(Stat TotalPrivate Avg)
}
$result|Format-List
if($Scenario -eq 'Idle'){
    Write-Host ("Idle engineering targets: app CPU average <1%; app working set preferably <80 MiB. Observed CPU {0}%, working set {1} MiB." -f $result.AppCpuPercentAvg,$result.AppWorkingSetMiBAvg)
} elseif($Scenario -eq 'Online'){
    Write-Host ("Online engineering target: app working set preferably <120 MiB. Observed {0} MiB." -f $result.AppWorkingSetMiBAvg)
}
Write-Host 'Measurements vary by hardware, mode and activity. A worker that exits between samples can understate total CPU. No results are uploaded.'
