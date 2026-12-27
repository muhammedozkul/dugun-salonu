#!/bin/zsh
# Kurdele'yi çift tıkla aç: derler, veritabanını hazırlar ve tarayıcıyı açar.
cd "$(dirname "$0")/src/Kurdele.Web" || exit 1
command -v dotnet >/dev/null || { echo ".NET 10 SDK bulunamadı. https://dotnet.microsoft.com adresinden kur."; read; exit 1; }
dotnet build -v q --nologo || { echo "Derleme başarısız."; read; exit 1; }
(sleep 4; open "http://127.0.0.1:8784") &
echo "Kurdele çalışıyor: http://127.0.0.1:8784  (kapatmak için bu pencereyi kapat)"
dotnet run --no-build --launch-profile Kurdele
