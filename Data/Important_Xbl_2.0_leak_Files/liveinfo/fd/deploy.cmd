net use n: \\splante-core1\c$\esp

if "%1" == "retail" goto retail

:debug
copy /y %_NTTREE%\drop\debug\liveinfo\*      n:\webroot\liveinfo
copy /y %_NTTREE%\drop\debug\liveinfo\bin\*  n:\webroot\liveinfo\bin
goto end

:retail
copy /y %_NTTREE%\drop\retail\liveinfo\*     n:\webroot\liveinfo
copy /y %_NTTREE%\drop\retail\liveinfo\bin\* n:\webroot\liveinfo\bin
goto end

:end
xcopy /y %_NTTREE%\private\server\liveinfo\fd\*.cs n:\splante\src
xcopy /y %_NTTREE%\private\common\protocol\*.cs    n:\splante\src

net use n: /d
