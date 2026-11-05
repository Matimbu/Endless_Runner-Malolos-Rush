# Original vector-style museum pictograms. Rebuilds the transparent 256px Unity sprites.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$output = Join-Path $PSScriptRoot '../Assets/MalolosRush/UI/Resources/MuseumStamps_v01'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$ink = '#354064'; $gold = '#F5C653'; $red = '#DA7054'; $blue = '#70BEDA'; $cream = '#FFF0C3'; $green = '#7EB394'
function Brush($c) { [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($c)) }
function Box($x,$y,$w,$h,$c) {
    $b = Brush $c; $script:g.FillRectangle($b,[single]$x,[single]$y,[single]$w,[single]$h); $b.Dispose()
    $p = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml($ink),2.2)
    $script:g.DrawRectangle($p,[single]$x,[single]$y,[single]$w,[single]$h); $p.Dispose()
}
function Oval($x,$y,$w,$h,$c) {
    $b = Brush $c; $script:g.FillEllipse($b,[single]$x,[single]$y,[single]$w,[single]$h); $b.Dispose()
    $p = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml($ink),2.2)
    $script:g.DrawEllipse($p,[single]$x,[single]$y,[single]$w,[single]$h); $p.Dispose()
}
function Stroke($coords,$c=$ink,$width=2.2) {
    $pts = [System.Drawing.PointF[]]@($(for($j=0;$j -lt $coords.Count;$j+=2){[System.Drawing.PointF]::new($coords[$j],$coords[$j+1])}))
    $p = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml($c),$width)
    $p.StartCap = $p.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $script:g.DrawLines($p,$pts); $p.Dispose()
}
function Poly($coords,$c) {
    $pts = [System.Drawing.PointF[]]@($(for($j=0;$j -lt $coords.Count;$j+=2){[System.Drawing.PointF]::new($coords[$j],$coords[$j+1])}))
    $b=Brush $c; $script:g.FillPolygon($b,$pts); $b.Dispose()
    $p=[System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml($ink),2.2); $script:g.DrawPolygon($p,$pts); $p.Dispose()
}
function House($kind) {
    Box 19 44 62 39 $cream
    if($kind -eq 0){ Poly @(13,45,50,17,87,45) $red }
    if($kind -eq 1){ Poly @(12,44,26,26,74,26,88,44) $red; Box 19 62 62 21 '#B6A5A0' }
    if($kind -eq 2){ Poly @(14,44,50,21,86,44) $gold; Box 14 79 72 7 '#A49BA7'; foreach($x in @(24,44,64)){ Box $x 47 10 32 '#D9E4DE' } }
    if($kind -eq 3){ Poly @(14,44,50,20,86,44) '#A5726B'; Box 42 14 16 20 $cream; Poly @(40,14,50,5,60,14) $red }
    if($kind -ne 2){ foreach($x in @(26,59)){ Box $x 50 15 14 $blue; Stroke @(($x+7),50,($x+7),64) } ; Box 44 65 13 18 '#A57960' }
    Box 14 84 72 5 '#AAB8A7'
}
function Person($color,$hat=0,$detail=0) {
    Oval 35 12 30 31 '#EEC29B'
    Poly @(35,43,22,53,17,91,34,91,37,68,37,93,68,93,64,68,68,91,83,91,77,53,65,43,50,50) $color
    Stroke @(50,51,50,88) '#F5C653' 3
    if($hat -eq 1){ Poly @(24,19,34,7,64,7,75,19) $gold; Stroke @(20,20,80,20) $ink 4 }
    if($hat -eq 2){ Box 32 6 36 12 $color; Poly @(30,18,72,18,63,24,32,23) $ink }
    if($hat -eq 3){ Poly @(29,17,40,4,65,10,72,19) $red }
    if($detail -eq 1){ Stroke @(30,49,65,91) '#F1D998' 7 }
    if($detail -eq 2){ Box 63 58 23 29 $cream; Stroke @(69,66,80,66,69,72,80,72) $ink 1.6 }
    if($detail -eq 3){ Stroke @(59,29,65,28) $ink 4; Stroke @(38,34,46,36,54,34,61,36) $ink 2.8 }
}
$ids = @('bahay_na_bato','casa_real','golden_crown','presidential_suit','singkaban_suit','silver_karatig','ensaymada','barong_tagalog','barasoain_church','kalesa','municipal_building','heritage_house','malolos_cathedral','bautista_house','heneral_luna','katipunero','del_pilar','farmer','khaki_revolutionary','officer_1899','macarthur','congress_delegates','pedro_paterno','women_of_malolos','singkaban_powerup','inipit','marcelo_statue')
foreach($id in $ids){
    $bitmap = [System.Drawing.Bitmap]::new(384,384)
    $script:g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.ScaleTransform(3.84,3.84)
    switch($id){
        bahay_na_bato { House 1 }
        casa_real { House 2; Box 37 34 26 8 $cream }
        golden_crown { Poly @(17,34,30,47,35,20,50,44,65,20,70,47,83,34,74,76,26,76) $gold; Box 26 74 48 10 $gold; Oval 44 56 12 12 $red; Oval 32 18 7 7 $blue; Oval 61 18 7 7 $blue }
        presidential_suit { Person '#466C9F' 0 1 }
        singkaban_suit { Poly @(40,32,34,51,15,90,85,90,66,51,60,32) '#DC6C92'; Oval 38 9 24 27 '#EEC29B'; Poly @(30,37,40,32,50,42,60,32,70,37,62,53,38,53) $cream; Stroke @(28,78,72,78) $gold 5; Oval 65 18 12 12 $gold }
        silver_karatig { Box 12 34 76 45 '#C0CDD5'; Poly @(12,35,24,23,68,23,88,35) $blue; Box 21 41 22 19 $blue; Box 49 41 25 19 $blue; Stroke @(57,42,57,58); Box 12 66 76 9 $red; Oval 23 73 18 18 $ink; Oval 65 73 18 18 $ink; Box 9 58 8 8 $gold; Box 83 58 8 8 $gold }
        ensaymada { Oval 12 65 76 22 '#C8E1EB'; Oval 18 29 64 49 '#EDAA58'; Oval 29 34 44 33 '#FAD17F'; Stroke @(36,55,38,44,54,42,64,49,62,59,50,65,38,62,29,54) '#B37549' 4; foreach($x in @(28,43,57,70)){Stroke @($x,35,($x+5),40) $cream 4} }
        barong_tagalog { Person $cream 0 0; Stroke @(44,55,42,77,46,84) '#BBA375' 2; Stroke @(56,55,58,77,54,84) '#BBA375' 2 }
        barasoain_church { House 0; Box 17 26 17 58 $cream; Poly @(15,27,25,9,36,27) $red; Box 23 33 6 14 $blue; Stroke @(50,7,50,20); Stroke @(44,12,56,12); Oval 44 40 12 12 $blue }
        kalesa { Oval 19 71 24 24 $ink; Oval 23 75 16 16 $gold; Oval 62 73 21 21 $ink; Oval 66 77 13 13 $gold; Box 21 45 47 30 '#555566'; Poly @(15,44,25,24,63,24,75,44) $ink; Box 31 45 25 18 $cream; Stroke @(69,66,87,52,87,34) '#A8784E' 5; Oval 78 26 15 16 '#A8784E' }
        municipal_building { House 2; Box 40 13 20 18 $cream; Oval 44 17 12 12 $blue; Stroke @(50,18,50,23,55,23) }
        heritage_house { House 0; Box 18 70 64 12 '#80AE9C'; Stroke @(22,72,77,72); Stroke @(27,72,27,81,38,81,38,72,49,72,49,81,60,81,60,72,71,72,71,81) }
        malolos_cathedral { House 3; Box 71 23 16 60 $cream; Poly @(68,24,79,9,90,24) '#8AA49C'; Oval 74 32 10 10 $gold; Stroke @(50,2,50,11); Stroke @(46,6,54,6) }
        bautista_house { House 1; Box 12 44 76 8 $cream; foreach($x in @(22,68)){Oval $x 54 10 10 '#BCA997'; Poly @($x,65,($x+10),65,($x+13),82,($x-3),82) '#BCA997'} }
        heneral_luna { Person '#3C6593' 2 3; Stroke @(29,49,67,86) $gold 6 }
        katipunero { Person $cream 3 1; Box 61 66 24 18 $red; Stroke @(66,69,66,80,66,75,73,69,66,75,73,80) $cream 2 }
        del_pilar { Person '#BA9D76' 0 2; Poly @(20,73,31,36,39,30,36,45) $blue; Stroke @(20,73,34,38) $ink 2 }
        farmer { Person $green 1 0; Stroke @(78,40,78,93) '#9F7255' 5; Stroke @(66,40,90,40,90,32) $ink 3 }
        khaki_revolutionary { Person '#BAA27E' 1 1; Box 38 78 28 8 '#8E6A50' }
        officer_1899 { Person '#718C98' 2 1; Box 20 53 13 6 $gold; Box 67 53 13 6 $gold }
        macarthur { Person '#C3AC80' 2 3; Box 33 8 34 7 $gold; Stroke @(37,28,46,28,49,31,52,28,63,28) $ink 3 }
        congress_delegates { Poly @(12,38,50,10,88,38) $red; Box 15 39 70 12 $cream; foreach($x in @(23,44,65)){Oval $x 50 13 14 '#EEC29B'; Box ($x-3) 66 19 20 '#638395'}; Box 12 82 76 10 '#BC8A62' }
        pedro_paterno { Person '#665974' 0 2; Box 19 77 65 14 '#B48969'; Stroke @(38,27,45,27,47,30,51,27,60,27) $ink 2 }
        women_of_malolos { foreach($x in @(15,55)){Oval $x 17 27 28 '#EEC29B'; Poly @($x,45,($x+27),45,($x+37),85,($x-8),85) '#CF83A0'}; Box 33 53 35 38 $cream; Stroke @(40,62,61,62,40,69,61,69,40,77,55,77) $ink 2 }
        singkaban_powerup { Stroke @(18,87,18,37,25,21,40,14,60,14,75,21,82,37,82,87) $green 10; foreach($xy in @(@(19,34),@(30,17),@(50,11),@(70,17),@(81,34))){Oval ($xy[0]-8) ($xy[1]-8) 16 16 '#DD8198'; Oval ($xy[0]-3) ($xy[1]-3) 6 6 $gold}; Poly @(21,38,34,43,47,38,60,43,79,38,70,57,57,49,43,57,30,49) $gold }
        inipit { Oval 10 72 80 17 $blue; Box 17 35 66 42 '#E8AE57'; Box 17 47 66 13 '#FFF0B9'; Box 17 32 66 14 '#F6D391'; Stroke @(21,38,77,38) '#FFF0B9' 3; Stroke @(50,34,50,75) '#B8874B' 2 }
        marcelo_statue { Box 26 76 48 15 '#A4ACAC'; Box 33 66 34 10 '#C2C7BE'; Oval 40 13 20 23 '#8D8F70'; Poly @(38,37,29,49,33,66,67,66,71,49,62,37) '#8D8F70'; Box 48 42 25 20 '#B9B994'; Stroke @(45,26,53,28,59,26) $ink 2.7 }
    }
    $g.Dispose()
    $small = [System.Drawing.Bitmap]::new(256,256)
    $sg = [System.Drawing.Graphics]::FromImage($small); $sg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $sg.DrawImage($bitmap,0,0,256,256); $sg.Dispose(); $bitmap.Dispose()
    $small.Save((Join-Path $output "$id.png"),[System.Drawing.Imaging.ImageFormat]::Png); $small.Dispose()
}
Write-Output "Built $($ids.Count) museum stamp icons."
