# Tek dosyalık Tamga.exe üretir: publish\Tamga.exe
# Hedef bilgisayarda .NET kurulu olması gerekmez; exe'yi kopyalayıp çalıştırmak yeterli.
dotnet publish "$PSScriptRoot\src\Tamga" -c Release -r win-x64 --self-contained `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o "$PSScriptRoot\publish"
