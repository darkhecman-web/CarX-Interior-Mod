param([ValidateSet("Install","Restore")] [string]$Mode="Install")
$ErrorActionPreference="Stop"
$root=Split-Path -Parent $PSScriptRoot
$plugins=Join-Path $root 'BepInEx/plugins'
$dir=Join-Path $root 'CarX Drift Racing Online 2_Data/StreamingAssets/aa/StandaloneWindows64'
$bak=Join-Path $root 'Backup_CarXFull_043_081_TRD02'
$undo=$Mode -eq "Restore"
if(!(Test-Path -LiteralPath (Join-Path $root 'CarX Drift Racing Online 2.exe')) -or !(Test-Path -LiteralPath $plugins)){throw "Extract beside the game exe. BepInEx 6 IL2CPP is required."}
if(Get-Process -Name 'CarX Drift Racing Online 2' -ErrorAction SilentlyContinue){throw 'Close the game first'}
function Digest($file){
 if(!(Test-Path -LiteralPath $file -PathType Leaf)){return 'absent'}
 return (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
}
function Transfer($src,$dst,$expected){
 if($expected -eq 'absent'){
  if(Test-Path -LiteralPath $dst){Remove-Item -LiteralPath $dst}
 }else{Copy-Item -LiteralPath $src -Destination $dst -Force}
 if((Digest $dst) -ne $expected){throw "Check failed for $dst"}
}
$rows=@(Import-Csv -LiteralPath (Join-Path $PSScriptRoot 'files.csv'))
if($rows.Count -ne 8){throw "Incomplete file list"}
$state=Join-Path $bak 'before.csv'
if($undo){
 $before=@(Import-Csv -LiteralPath $state)
 if($before.Count -ne 8){throw 'Incomplete backup'}
}else{
 foreach($file in Get-ChildItem -LiteralPath $plugins -File -Recurse -Filter '*.dll'){
  if($file.Name -eq 'CockpitPilot.dll' -or ($file.Name -in @('WheelTuning.dll','S13Pilot.dll') -and $file.DirectoryName -ne $plugins)){
   throw "Move conflicting plugin outside BepInEx first: $file"
  }
 }
}
$unknown=$false
$plan=@(foreach($row in $rows){
 $n=$row.name
 if($n -match '^car_data_cars_[a-z0-9_]+[.]bundle$'){$folder='Bundles';$target=Join-Path $dir $n}
 elseif($n -in @('WheelTuning.dll','S13Pilot.dll','S13Pilot.dat')){$folder='Plugins';$target=Join-Path $plugins $n}
 else{throw 'Invalid name'}
 $pkg=Join-Path $PSScriptRoot "$folder/$n"
 $copy=Join-Path $bak $n
 $now=Digest $target
 if($row.new -notmatch '^[a-f0-9]{64}$' -or (Digest $pkg) -ne $row.new){throw "Broken package: $n"}
 if($undo){
  $old=($before|Where-Object name -eq $n).hash
  if(!$old -or (Digest $copy) -ne $old -or $now -notin @($row.new,$old)){throw "Unexpected file or backup: $n"}
  $from=$copy;$want=$old
 }else{
  if($folder -eq 'Bundles'){
   if($now -eq 'absent'){throw "Missing game file: $n"}
   if($now -notin @($row.new,$row.old,$row.v041,$row.v042,$row.v043,$row.trd01)){$unknown=$true;Write-Host "Unrecognized original or modified bundle: $n"}
  }
  $from=$pkg;$want=$row.new
 }
 [pscustomobject]@{name=$n;hash=$now;dest=$target;src=$from;want=$want;backup=$copy;package=$pkg}
})
$todo=@($plan|Where-Object {$_.hash -ne $_.want})
if(!$todo.Count){Write-Host 'Already in requested state';return}
if(!$undo -and (Test-Path -LiteralPath $bak)){throw 'Backup already exists. Keep it safe and restore first.'}
if($unknown){
 if((Read-Host 'Only for clean 0.22.0 files. Other modifications will be overwritten. Type 0.22.0 to confirm') -ne '0.22.0'){return}
}
if((Read-Host "$Mode $($todo.Count) files? Type Y to confirm") -ne 'Y'){return}
if(!$undo){
 [void](New-Item -ItemType Directory -Path $bak)
 foreach($item in $plan){if($item.hash -ne 'absent'){Transfer $item.dest $item.backup $item.hash}}
 $plan|Select-Object name,hash|Export-Csv -LiteralPath $state -NoTypeInformation
}
$changed=@()
try{
 foreach($item in $todo){
  if((Digest $item.dest) -ne $item.hash){throw 'Game files changed'}
  $changed+=$item
  Transfer $item.src $item.dest $item.want
 }
}catch{
 $failure=$_
 foreach($item in $changed){
  try{if($undo){Transfer $item.package $item.dest $item.hash}else{Transfer $item.backup $item.dest $item.hash}}catch{Write-Warning "Manual recovery required for $($item.name)"}
 }
 throw $failure
}
if($undo){Rename-Item -LiteralPath $bak -NewName ('Restored_CarXFull_'+(Get-Date -Format yyyyMMdd_HHmmss_fff))}
Write-Host "$Mode OK - Wheel Tuning 0.4.3 / S13 Pilot 0.8.1 / S80 TRD 0.2"
