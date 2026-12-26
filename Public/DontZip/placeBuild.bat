@echo off
setlocal enabledelayedexpansion

:: Source paths
set "sourceDll=C:\Users\pc\source\repos\OutwardEnemiesBalancer\OutwardEnemiesBalancer\Release\OutwardEnemiesBalancer.dll"
set "targetingDll=C:\Users\pc\source\repos\OutwardEnemiesBalancer\OutwardEnemiesBalancer\Release\EntityFinder.dll"

:: Profiles array (quoted entries for readability)
set profiles="Settings Isolated" "Development"

:: Base destination folder
set "baseProfilePath=F:\r2modmanPlus-local\OutwardDe\profiles"

:: --- Copy DLLs into each profile ---
if exist "%sourceDll%" (
    for %%p in (%profiles%) do (
        set "destinationDll=%baseProfilePath%\%%~p\BepInEx\plugins\gymmed-OutwardEnemiesBalancer"
        echo Copying "%sourceDll%" to "!destinationDll!"
        if not exist "!destinationDll!" mkdir "!destinationDll!"
        copy /Y "%sourceDll%" "!destinationDll!"

        if exist "%targetingDll%" (
            echo Copying "%targetingDll%" to "!destinationDll!"
            copy /Y "%targetingDll%" "!destinationDll!"
        ) else (
            echo Targeting dependency dll does not exist: "%targetingDll%"
        )
    )
) else (
    echo Source dll file does not exist!
)

pause
