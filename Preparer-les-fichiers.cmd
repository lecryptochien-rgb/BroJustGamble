@echo off
setlocal
pushd "%~dp0" || exit /b 1
if exist "Fichiers" (
  echo Le dossier Fichiers existe deja. Rien ne sera ecrase.
  goto finish
)
mkdir "Fichiers" || goto fail
if not exist "archives\BJG-Jeu.zip.part01" goto fail
if not exist "archives\BJG-Jeu.zip.part02" goto fail
if not exist "archives\BJG-Jeu.zip.part03" goto fail
if not exist "archives\BJG-Jeu.zip.part04" goto fail
copy /b "archives\BJG-Jeu.zip.part01"+"archives\BJG-Jeu.zip.part02"+"archives\BJG-Jeu.zip.part03"+"archives\BJG-Jeu.zip.part04" "Fichiers\BJG-Jeu.zip" >nul || goto fail
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; if ((Get-FileHash -LiteralPath 'Fichiers\BJG-Jeu.zip' -Algorithm SHA256).Hash -ne '6064acc5cf3868715f57de0a713441459a33a67cc22d27ad77d0717030775d16') { exit 1 }; Expand-Archive -LiteralPath 'Fichiers\BJG-Jeu.zip' -DestinationPath 'Fichiers\Jeu'" || goto fail
if not exist "archives\BJG-Unity.zip.part01" goto fail
if not exist "archives\BJG-Unity.zip.part02" goto fail
if not exist "archives\BJG-Unity.zip.part03" goto fail
if not exist "archives\BJG-Unity.zip.part04" goto fail
copy /b "archives\BJG-Unity.zip.part01"+"archives\BJG-Unity.zip.part02"+"archives\BJG-Unity.zip.part03"+"archives\BJG-Unity.zip.part04" "Fichiers\BJG-Unity.zip" >nul || goto fail
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; if ((Get-FileHash -LiteralPath 'Fichiers\BJG-Unity.zip' -Algorithm SHA256).Hash -ne 'a765f5a3b0c43d5a863da6fa549dca1f2e1ccaf8a6b2c6db9efe240496a3a9e9') { exit 1 }; Expand-Archive -LiteralPath 'Fichiers\BJG-Unity.zip' -DestinationPath 'Fichiers\Unity'" || goto fail
if not exist "Fichiers\Jeu\Visite.html" goto fail
if not exist "Fichiers\Unity\BroJustGamble\Assets\Scenes\NightShift.unity" goto fail
echo OK. Les deux versions sont dans le dossier Fichiers.
goto finish
:fail
echo Echec de la preparation. Verifie que tout le ZIP GitHub est bien extrait.
pause
popd
exit /b 1
:finish
pause
popd
exit /b 0
