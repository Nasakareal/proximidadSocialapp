$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$manifest = Join-Path $PSScriptRoot 'Platforms\Android\AndroidManifest.xml'
$plist = Join-Path $PSScriptRoot 'Platforms\iOS\Info.plist'
if (!(Test-Path $manifest) -or !(Test-Path $plist)) { throw 'Ejecuta este archivo dentro del proyecto MAUI.' }
$android = New-Object System.Xml.XmlDocument
$android.XmlResolver = $null
$android.Load($manifest)
$ns = 'http://schemas.android.com/apk/res/android'
$root = $android.DocumentElement
foreach ($name in @('android.permission.INTERNET','android.permission.ACCESS_COARSE_LOCATION','android.permission.ACCESS_FINE_LOCATION','android.permission.CAMERA')) {
    $exists = @($root.SelectNodes('uses-permission') | Where-Object { $_.GetAttribute('name', $ns) -eq $name }).Count -gt 0
    if (!$exists) {
        $node = $android.CreateElement('uses-permission')
        $attr = $android.CreateAttribute('android','name',$ns)
        $attr.Value = $name
        [void]$node.Attributes.Append($attr)
        [void]$root.AppendChild($node)
    }
}
$cameraFeature = @($root.SelectNodes('uses-feature') | Where-Object { $_.GetAttribute('name',$ns) -eq 'android.hardware.camera' }).Count -gt 0
if (!$cameraFeature) {
    $feature = $android.CreateElement('uses-feature')
    $a = $android.CreateAttribute('android','name',$ns); $a.Value = 'android.hardware.camera'; [void]$feature.Attributes.Append($a)
    $a = $android.CreateAttribute('android','required',$ns); $a.Value = 'false'; [void]$feature.Attributes.Append($a)
    [void]$root.AppendChild($feature)
}
$queries = $root.SelectSingleNode('queries')
if (!$queries) { $queries = $android.CreateElement('queries'); [void]$root.AppendChild($queries) }
$hasCapture = @($queries.SelectNodes('intent/action') | Where-Object { $_.GetAttribute('name',$ns) -eq 'android.media.action.IMAGE_CAPTURE' }).Count -gt 0
if (!$hasCapture) { $intent = $android.CreateElement('intent'); $action = $android.CreateElement('action'); $a = $android.CreateAttribute('android','name',$ns); $a.Value = 'android.media.action.IMAGE_CAPTURE'; [void]$action.Attributes.Append($a); [void]$intent.AppendChild($action); [void]$queries.AppendChild($intent) }
$android.Save($manifest)
$ios = New-Object System.Xml.XmlDocument
$ios.XmlResolver = $null
$ios.Load($plist)
$dict = $ios.SelectSingleNode('/plist/dict')
$entries = @{
    NSLocationWhenInUseUsageDescription = 'La ubicación permite registrar las coordenadas de las actividades institucionales.'
    NSCameraUsageDescription = 'La cámara permite registrar evidencias fotográficas de las actividades autorizadas.'
    NSPhotoLibraryUsageDescription = 'La fototeca permite seleccionar evidencias fotográficas para las actividades autorizadas.'
}
foreach ($key in $entries.Keys) {
    if (!($dict.SelectNodes('key') | Where-Object { $_.InnerText -eq $key })) {
        $k = $ios.CreateElement('key'); $k.InnerText = $key; [void]$dict.AppendChild($k)
        $v = $ios.CreateElement('string'); $v.InnerText = $entries[$key]; [void]$dict.AppendChild($v)
    }
}
$ios.Save($plist)
$colorsPath = Join-Path $PSScriptRoot 'Resources\Styles\Colors.xaml'
if (Test-Path $colorsPath) {
    $colors = New-Object System.Xml.XmlDocument
    $colors.XmlResolver = $null
    $colors.Load($colorsPath)
    $xaml = 'http://schemas.microsoft.com/winfx/2009/xaml'
    $palette = @{ Primary = '#79529B'; PrimaryDark = '#101C30'; PrimaryDarkText = '#FFFFFF'; Secondary = '#F1EBF6'; SecondaryDarkText = '#152238'; Tertiary = '#152238' }
    foreach ($node in $colors.DocumentElement.ChildNodes) {
        if ($node -is [System.Xml.XmlElement] -and $node.LocalName -eq 'Color') {
            $key = $node.GetAttribute('Key', $xaml)
            if ($palette.ContainsKey($key)) { $node.InnerText = $palette[$key] }
        }
    }
    $colors.Save($colorsPath)
}
Write-Output 'Permisos y colores configurados para Android e iOS.' 
