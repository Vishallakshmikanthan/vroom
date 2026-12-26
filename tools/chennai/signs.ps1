# Rasterise bilingual shop boards with Windows text shaping.
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$rows=@(
    'உணவகம்|VEG RESTAURANT|8e3326','தேநீர்|TEA STALL|1c634c','மருந்தகம்|PHARMACY|176a70',
    'புத்தக நிலையம்|BOOK CENTRE|254274','பழமுதிர் நிலையம்|FRESH FRUIT|875222',
    'காபி|FILTER COFFEE|623524','ஜவுளி|SILKS|892645','பேக்கரி|BAKERY|275454',
    'சென்னை|CHENNAI CENTRAL|234068','சென்னை|MTC   •   CHENNAI|262c34',
    'எக்ஸ்பிரஸ் அவென்யூ|EXPRESS AVENUE|422826','பீனிக்ஸ் மார்க்கெட்சிட்டி|PHOENIX MARKETCITY|1e3342')
$vis=[Windows.Media.DrawingVisual]::new()
$ctx=$vis.RenderOpen()
for($j=0;$j -lt $rows.Count;$j++){
    $ta,$en,$color=$rows[$j].Split('|')
    $brush=[Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString('#'+$color))
    $ctx.DrawRectangle($brush,$null,[Windows.Rect]::new(0,128*$j,512,128))
    foreach($lang in 0,1){
        $label=if($lang){ $en }else{ $ta }
        $type=if($lang){ 'Arial Bold' }else{ 'Nirmala UI Bold' }
        $size=if($lang){ 30 }else{ 40 }
        do{
            $ft=[Windows.Media.FormattedText]::new($label,[Globalization.CultureInfo]::InvariantCulture,[Windows.FlowDirection]::LeftToRight,[Windows.Media.Typeface]::new($type),$size,[Windows.Media.Brushes]::Ivory,1.0)
            $size--
        }while($ft.Width -gt 475)
        $ctx.DrawText($ft,[Windows.Point]::new((512-$ft.Width)/2,128*$j+$(if($lang){77}else{6})))
    }
}
$ctx.Close()
$bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new(512,1536,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$bmp.Render($vis)
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
$file=[IO.File]::Create((Join-Path $PWD 'VroomUnity/Assets/Chennai/Signs.png'))
try{$enc.Save($file)}finally{$file.Close()}
