$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Join-Path $PWD 'AutoDoc/Temp/Grizzik/evidence/ogre-hunter-20261112'
$media=Join-Path $PWD 'AutoDoc/media/art/grizzik-ogre-hunter-20261112';New-Item -ItemType Directory -Path $media -Force|Out-Null
$font=[Drawing.Font]::new('Arial',12);$pen=[Drawing.Pen]::new([Drawing.Color]::Cyan,1)
function Write-Board($items,$dest,$cols){
 $w=720;$h=430;$rows=[int][Math]::Ceiling($items.Count/$cols);$c=[Drawing.Bitmap]::new($w*$cols,454*$rows);$g=[Drawing.Graphics]::FromImage($c);$g.Clear([Drawing.Color]::FromArgb(26,33,41))
 for($i=0;$i -lt $items.Count;$i++){
  $x=($i%$cols)*$w;$y=[int][Math]::Floor($i/$cols)*454;$b=[Drawing.Bitmap]::FromFile($items[$i].Path)
  $g.DrawImage($b,[Drawing.Rectangle]::new($x,$y+24,$w,$h),[Drawing.Rectangle]::new(60,240,$w,$h),[Drawing.GraphicsUnit]::Pixel)
  $g.DrawString($items[$i].Label,$font,[Drawing.Brushes]::White,$x,$y);$g.DrawLine($pen,[single]$x,[single]($y+394.66953),[single]($x+$w),[single]($y+394.66953));$b.Dispose()
 }
 $g.Dispose();$c.Save($dest,[Drawing.Imaging.ImageFormat]::Png);$c.Dispose()
}
foreach($kind in @('neutral','high-blue','high-red')){
 $items=@()
 foreach($clip in @('Idle','Fatigue','Movement','MeleeAttack','PrimaryAttack','HitReaction_Light','HitReaction_Heavy')){
  $n=if($clip -like 'Hit*' -or $clip -eq 'PrimaryAttack'){1}else{2}
  for($i=1;$i -le $n;$i++){$items+=@{Path=(Join-Path $root ($kind+'/Goblin_GrizzikFusion_OgreHunter_'+$clip+'/frame-'+$i.ToString('00')+'-right.png'));Label=($clip+' '+$i)}}
 }
 $name=@{'neutral'='all-poses-neutral.png';'high-blue'='all-poses-blue.png';'high-red'='all-poses-red.png'}[$kind]
 Write-Board $items (Join-Path $media $name) 3
 if($kind -eq 'high-blue'){
  Write-Board @($items[0..5]) (Join-Path $media 'basic-blue.png') 3
  Write-Board @($items[6..8]) (Join-Path $media 'combat-blue.png') 3
  Write-Board @($items[9..10]) (Join-Path $media 'hit-blue.png') 2
 }
}
$compare=@()
foreach($v in @('Goblin_GrizzikFusion_OgreHunter','Goblin_Ogre','Goblin_OgreWarrior','Goblin_GrizzikFusion_HappyOgre')){
 $folder=if($v -eq 'Goblin_GrizzikFusion_OgreHunter'){'high-blue'}else{'ref-blue/'+$v}
 for($i=1;$i -le 2;$i++){$compare+=@{Path=(Join-Path $root ($folder+'/'+$v+'_Idle/frame-'+$i.ToString('00')+'-right.png'));Label=($v+' '+$i)}}
}
Write-Board $compare (Join-Path $media 'ogre-body-comparison.png') 4
$font.Dispose();$pen.Dispose()
'Seven media boards composed solely from fixed-camera native captures.'

