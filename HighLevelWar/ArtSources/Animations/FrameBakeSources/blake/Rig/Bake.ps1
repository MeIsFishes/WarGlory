# Run with PowerShell 7 from the repository root. Only prepares authoring
# PNGs. Unity's scoped resolution exporter owns all runtime assets.
param([switch]$ReferencesOnly,[switch]$CommandOnly)
$ErrorActionPreference = 'Stop'
$p='ArtSources/Animations/FrameBakeSources/blake'
$r="$p/Rig"
$out='ArtSources/Animations/Work/Blake/Rig'
$stage='ArtSources/Animations/Work/Blake/BowFrames'
New-Item -ItemType Directory -Force $out,$stage | Out-Null
Add-Type -AssemblyName System.Drawing
$refs=@('System.Drawing.Common','System.Drawing.Primitives','System.Linq','System.Private.Windows.Core','System.Private.Windows.GdiPlus','System.Collections','System.Runtime.InteropServices','System.Memory','System.Numerics.Vectors')
Add-Type -Path "$r/BlakeRig.cs" -ReferencedAssemblies $refs
if($CommandOnly){
    $pins=Get-Content "$r/CommandPins.json" -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
    foreach($id in $pins.Keys){
        $v=$pins[$id]
        $grade=[int]::Parse($id[1].ToString())-1
        if($id[0] -eq 'W'){$grade+=5}
        [BlakeRig]::Command($id,$grade,$v.fit,$v.grip,$v.silhouette)
        Copy-Item -LiteralPath "$out/$id-command.png" -Destination "$p/Layers/$id-command.png" -Force
    }
    return
}
$redraw=Get-Content "$r/RedrawPins.json" -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
$poses=Get-Content "$r/BodyPins.json" -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
if($ReferencesOnly){
    New-Item -ItemType Directory -Force "$out/References" | Out-Null
}
[BlakeRig]::Bake($ReferencesOnly.IsPresent)
if($ReferencesOnly){
    foreach($id in $poses.Keys){
        $v=$poses[$id]
        $grade=[int]::Parse($id[1].ToString())-1
        if($id[0] -eq 'W'){$grade+=5}
        [BlakeRig]::Pose($id,$grade,$v[0],$v[1],$v[2],$v[3],$v[4],$ReferencesOnly.IsPresent)
    }
    return
}
$tones=Get-Content "$r/Tone.json" -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
foreach($id in $redraw.Keys){
    [BlakeRig]::Redraw($id,$redraw[$id],$tones[$id])
}
if($redraw.Count -ne 33 -or ($poses.Keys | Where-Object { !$redraw.Contains($_) })){throw "Incomplete painting set"}
$placements=((Get-Content "$p/Placements.js" -Raw -Encoding utf8) -replace '^const placements = ','') -replace ';\s*$','' |ConvertFrom-Json -AsHashtable
$copied=[Collections.Generic.HashSet[string]]::new()
$keys=foreach($key in $placements.Keys){
    $layers=$placements[$key]
    $changed=$false
    foreach($a in $layers){
        $id=$a[0]
        if($poses.Contains($id)){
            $a[1]=0;$a[2]=0;$a[3]=1728;$a[4]=1536
        }elseif($id -notmatch '^[HW][1-5]-(walk[1-4]|shot)$'){continue}
        if($copied.Add($id)){Copy-Item "$out/$id.png" "$p/Layers/$id.png" -Force}
        $changed=$true
    }
    if(!$changed){continue}
    $frame=[Drawing.Bitmap]::new(1728,1536)
    $g=[Drawing.Graphics]::FromImage($frame)
    $g.InterpolationMode='HighQualityBicubic'
    $g.PixelOffsetMode='HighQuality'
    try {
        foreach($a in $layers){
            $src=[Drawing.Bitmap]::new((Resolve-Path "$p/Layers/$($a[0]).png").Path)
            try {
                if($a[3] -eq 1728 -and $a[4] -eq 1536){
                    $g.DrawImageUnscaled($src,0,0)
                }else{
                    $g.DrawImage($src,[Drawing.RectangleF]::new($a[1],$a[2],$a[3],$a[4]))
                }
            }finally{$src.Dispose()}
        }
        $frame.Save("$stage/$key.png",[Drawing.Imaging.ImageFormat]::Png)
        $key
    }finally{$g.Dispose();$frame.Dispose()}
}
if($keys.Count -ne 113 -or $copied.Count -ne 73){throw "Unexpected actor coverage $($keys.Count) / $($copied.Count)"}
$keys | Set-Content "$stage/Keys.txt" -Encoding utf8
$rows=foreach($key in $placements.Keys){
    $layers=foreach($a in $placements[$key]){
        '["'+$a[0]+'", '+(($a[1..4]|ForEach-Object {$_.ToString('0.0####',[cultureinfo]::InvariantCulture)}) -join ', ')+']'
    }
    '"'+$key+'": ['+($layers -join ', ')+']'
}
('const placements = {'+($rows -join ",`n")+'};')|Set-Content "$p/Placements.js" -Encoding utf8
